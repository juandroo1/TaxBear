using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;

using Microsoft.Extensions.Options;

namespace TaxBear.Web.Security;

/// <summary>Eine Grenze: höchstens so viele Anfragen je Zeitfenster.</summary>
internal sealed record RateLimit(int PermitLimit, TimeSpan Window);

/// <summary>
/// Grenzen des Rate-Limitings (Tasks 5.2 und 5.3, AK-8.1; Entscheidungsprotokoll vom 2026-12-15). Sie stehen fest im
/// Code und nicht in <c>.env</c>; Tests setzen kleinere Werte über die Dienste.
/// </summary>
internal sealed class RateLimitSettings
{
    /// <summary>Katalog-API je Adresse: Ein Aufruf des Fragebogens braucht 3 Anfragen.</summary>
    public RateLimit Catalog { get; set; } = new(300, TimeSpan.FromMinutes(1));

    /// <summary>Meldungen je Adresse.</summary>
    public RateLimit Feedback { get; set; } = new(5, TimeSpan.FromMinutes(10));

    /// <summary>Meldungen insgesamt über alle Adressen; zählt nur, was das Limit je Adresse und die Prüfung bestanden hat.</summary>
    public RateLimit FeedbackTotal { get; set; } = new(100, TimeSpan.FromHours(1));

    /// <summary>
    /// Nachrichten für die Nutzungszahlen je Adresse (Task 5.3): Ein Fragebogen braucht 2, das reicht für 15 Fragebogen
    /// über denselben Anschluss.
    /// </summary>
    public RateLimit Statistics { get; set; } = new(30, TimeSpan.FromMinutes(10));
}

/// <summary>
/// Rate-Limiting der APIs je Adresse, nur im Arbeitsspeicher (plan.md, Abschnitt 6): Die Zähler einer Adresse verwirft
/// der Server rund 10 s nach dem Ende ihres Zeitfensters. Hinter Caddy wirkt die Grenze je Person erst mit den Forwarded
/// Headers aus Task 6.1; bis dahin teilen sich alle Anfragen über den Proxy eine Adresse.
/// </summary>
internal static class RateLimits
{
    public const string CatalogPolicy = "catalog";
    public const string FeedbackPolicy = "feedback";
    public const string StatisticsPolicy = "stats";
    public const string TooManyRequestsTitle = "Zu viele Anfragen. Bitte versuch es später noch einmal.";

    /// <summary>Schlüssel für Anfragen ohne Adresse, etwa im Test-Server.</summary>
    internal const string UnknownClient = "unbekannt";

    public static IServiceCollection AddTaxBearRateLimits(this IServiceCollection services)
    {
        services.AddOptions<RateLimitSettings>();
        services.AddSingleton<FeedbackTotalLimiter>();

        // Kein globaler Limiter: Die Doku lässt offen, wie er mit einer Richtlinie je Endpunkt zusammenspielt, und
        // abgelehnte Anfragen sollen die Gesamtgrenze der Meldungen nicht aufbrauchen (FeedbackEndpoints).
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (context, _) => new ValueTask(WriteTooManyRequestsAsync(context.HttpContext, context.Lease));
            options.AddPolicy(CatalogPolicy, context => PerClient(context, settings => settings.Catalog));
            options.AddPolicy(FeedbackPolicy, context => PerClient(context, settings => settings.Feedback));
            options.AddPolicy(StatisticsPolicy, context => PerClient(context, settings => settings.Statistics));
        });
        return services;
    }

    /// <summary>Antwort 429 als Problem im JSON (RFC 9457), mit <c>Retry-After</c>, wenn der Limiter die Wartezeit kennt.</summary>
    public static Task WriteTooManyRequestsAsync(HttpContext context, RateLimitLease lease)
    {
        SetRetryAfter(context.Response, lease);
        return TooManyRequests().ExecuteAsync(context);
    }

    /// <summary>Setzt <c>Retry-After</c> in ganzen Sekunden, mindestens 1.</summary>
    public static void SetRetryAfter(HttpResponse response, RateLimitLease lease)
    {
        if (lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            var seconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
            response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
        }
    }

    public static IResult TooManyRequests() =>
        Results.Problem(statusCode: StatusCodes.Status429TooManyRequests, title: TooManyRequestsTitle);

    /// <summary>
    /// Schlüssel je Adresse: IPv4 einzeln, IPv6 je /64-Netz, weil ein Anschluss oft ein ganzes Netz hat; IPv4 in IPv6
    /// zählt als IPv4. Der Schlüssel bleibt im Arbeitsspeicher und kommt in kein Log.
    /// </summary>
    internal static string ClientKey(IPAddress? address)
    {
        if (address is null)
        {
            return UnknownClient;
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (address.AddressFamily != AddressFamily.InterNetworkV6)
        {
            return address.ToString();
        }

        var bytes = address.GetAddressBytes();
        Array.Clear(bytes, 8, 8);
        return $"{new IPAddress(bytes)}/64";
    }

    private static RateLimitPartition<string> PerClient(HttpContext context, Func<RateLimitSettings, RateLimit> select)
    {
        var limit = select(context.RequestServices.GetRequiredService<IOptions<RateLimitSettings>>().Value);
        return RateLimitPartition.GetFixedWindowLimiter(
            ClientKey(context.Connection.RemoteIpAddress),
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = limit.PermitLimit,
                Window = limit.Window,
                QueueLimit = 0,

                // Die Zeitfenster aller Adressen erneuert der partitionierte Limiter mit einem gemeinsamen Timer.
                AutoReplenishment = false,
            });
    }
}

/// <summary>Gesamtgrenze der Meldungen über alle Adressen (Entscheidungsprotokoll vom 2026-12-15, Task 5.2).</summary>
internal sealed class FeedbackTotalLimiter(IOptions<RateLimitSettings> settings) : IDisposable
{
    private readonly FixedWindowRateLimiter limiter = new(new FixedWindowRateLimiterOptions
    {
        PermitLimit = settings.Value.FeedbackTotal.PermitLimit,
        Window = settings.Value.FeedbackTotal.Window,
        QueueLimit = 0,
        AutoReplenishment = true,
    });

    /// <summary>Eine Meldung mehr; ist die Grenze erreicht, ist die Lease nicht erteilt und nennt die Wartezeit.</summary>
    public RateLimitLease Acquire() => limiter.AttemptAcquire();

    public void Dispose() => limiter.Dispose();
}
