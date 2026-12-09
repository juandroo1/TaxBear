namespace TaxBear.Web.Cli;

/// <summary>
/// CLI-Befehl <c>healthcheck</c> für den Docker-Healthcheck: ruft <c>/health</c> der laufenden App auf, damit das
/// Image weder curl noch wget braucht. Exitcode 0 heisst gesund, 1 nicht gesund oder nicht erreichbar
/// (Docker reserviert den Exitcode 2).
/// </summary>
internal static class HealthCheckCommand
{
    public const string Name = "healthcheck";

    private const int DefaultPort = 8080;

    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(3);

    /// <param name="args">Optional die URL; sonst <c>/health</c> auf 127.0.0.1 und dem ersten Port aus ASPNETCORE_HTTP_PORTS.</param>
    public static async Task<int> RunAsync(
        string[] args,
        TextWriter output,
        HttpMessageHandler? handler = null,
        TimeSpan? timeout = null)
    {
        Uri? uri;
        if (args.Length == 0)
        {
            uri = DefaultUri(Environment.GetEnvironmentVariable("ASPNETCORE_HTTP_PORTS"));
        }
        else if (!Uri.TryCreate(args[0], UriKind.Absolute, out uri))
        {
            output.WriteLine($"Invalid URL: {args[0]}");
            return 1;
        }

        using var client = handler is null ? new HttpClient() : new HttpClient(handler, disposeHandler: false);
        client.Timeout = timeout ?? DefaultTimeout;

        try
        {
            using var response = await client.GetAsync(uri);
            var healthy = response.IsSuccessStatusCode;
            output.WriteLine($"{(healthy ? "Healthy" : "Unhealthy")}: HTTP {(int)response.StatusCode} from {uri}");
            return healthy ? 0 : 1;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            output.WriteLine($"Unreachable: {uri} ({exception.Message})");
            return 1;
        }
    }

    public static Uri DefaultUri(string? httpPorts)
    {
        var first = httpPorts?
            .Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .FirstOrDefault();
        var port = int.TryParse(first, out var parsed) && parsed is > 0 and <= 65535 ? parsed : DefaultPort;
        return new Uri($"http://127.0.0.1:{port}/health");
    }
}
