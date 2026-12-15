using System.Globalization;
using System.Text;

using Microsoft.EntityFrameworkCore;

using Npgsql;

using TaxBear.Data;
using TaxBear.Web.Database;

using FeedbackRow = TaxBear.Data.Feedback;

namespace TaxBear.Web.Cli;

/// <summary>
/// CLI-Befehle <c>feedback list</c> und <c>feedback done</c> (Task 5.2, AK-5.2): Der Betreiber liest die Meldungen im
/// Container aus und markiert sie als erledigt; einen Admin-Bereich gibt es nicht. Exitcode 0 heisst in Ordnung, 1 Fehler
/// mit der Datenbank oder unbekannte ID, 2 falscher Aufruf. Die CLI migriert nicht; das macht <c>web</c> beim Start.
/// </summary>
internal static class FeedbackCommand
{
    public const string Name = "feedback";

    public const string MissingTableMessage =
        "Die Tabelle feedback fehlt: Die Datenbank ist noch nicht eingerichtet. Starte zuerst web (docker compose up -d).";

    private const string Usage =
        """
        Aufruf:
          feedback list [--all]
          feedback done <id> [<id> …]

        list  zeigt die neuen Meldungen, die älteste zuerst; mit --all auch die erledigten
        done  markiert Meldungen als erledigt; ist eine ID unbekannt, ändert der Befehl nichts
        """;

    /// <summary>
    /// Für <c>Program</c>: die Verbindung wie bei <c>web</c> aus Umgebung, appsettings und in Development den User Secrets.
    /// </summary>
    public static async Task<int> RunAsync(string[] args, TextWriter output)
    {
        if (Parse(args, output) is not { } command)
        {
            return 2;
        }

        // Ohne die Argumente: Der Konfiguration sagen «list» und «done» nichts.
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = [] });
        builder.Logging.ClearProviders();
        builder.Services.AddTaxBearDatabase();
        await using var app = builder.Build();
        await using var scope = app.Services.CreateAsyncScope();
        TaxBearDbContext db;
        try
        {
            db = scope.ServiceProvider.GetRequiredService<TaxBearDbContext>();
        }
        catch (InvalidOperationException exception) when (exception.Message == DatabaseSetup.MissingConnectionStringMessage)
        {
            output.WriteLine(exception.Message);
            return 1;
        }

        return await ExecuteAsync(command, output, db, CancellationToken.None);
    }

    /// <summary>Führt den Befehl mit der angegebenen Datenbank aus; für Tests.</summary>
    public static async Task<int> RunAsync(string[] args, TextWriter output, TaxBearDbContext db, CancellationToken cancellationToken) =>
        Parse(args, output) is { } command ? await ExecuteAsync(command, output, db, cancellationToken) : 2;

    private static Command? Parse(string[] args, TextWriter output)
    {
        switch (args)
        {
            case ["list"]:
                return new Command(All: false, Ids: []);
            case ["list", "--all"]:
                return new Command(All: true, Ids: []);
            case ["done", .. var texts] when texts.Length > 0:
                var ids = new List<Guid>();
                foreach (var text in texts)
                {
                    if (!Guid.TryParse(text, out var id))
                    {
                        output.WriteLine($"Keine gültige ID: {Printable(text)}");
                        output.WriteLine();
                        output.WriteLine(Usage);
                        return null;
                    }

                    ids.Add(id);
                }

                return new Command(All: false, Ids: ids.Distinct().ToList());
            default:
                output.WriteLine(Usage);
                return null;
        }
    }

    private static async Task<int> ExecuteAsync(Command command, TextWriter output, TaxBearDbContext db, CancellationToken cancellationToken)
    {
        try
        {
            return command.Ids.Count > 0
                ? await DoneAsync(db, command.Ids, output, cancellationToken)
                : await ListAsync(db, command.All, output, cancellationToken);
        }
        catch (Exception exception) when (DatabaseErrors.Find(exception) is { } database)
        {
            output.WriteLine(Describe(database));
            return 1;
        }
    }

    private static string Describe(NpgsqlException exception) => exception switch
    {
        PostgresException { SqlState: PostgresErrorCodes.UndefinedTable } => MissingTableMessage,
        PostgresException postgres => $"Fehler der Datenbank: {postgres.Message}",
        _ => $"Keine Verbindung zur Datenbank: {exception.Message}",
    };

    private static async Task<int> ListAsync(TaxBearDbContext db, bool all, TextWriter output, CancellationToken cancellationToken)
    {
        var entries = await db.Feedback
            .AsNoTracking()
            .Where(entry => all || entry.Status == FeedbackStatus.New)
            .OrderBy(entry => entry.CreatedAt)
            .ThenBy(entry => entry.Id)
            .ToListAsync(cancellationToken);
        output.WriteLine(Heading(entries, all));
        foreach (var entry in entries)
        {
            output.WriteLine();
            output.WriteLine(entry.Id.ToString("D"));
            output.WriteLine($"  {Details(entry, all)}");
            foreach (var line in Printable(entry.Message).Split('\n'))
            {
                output.WriteLine($"  {line}");
            }
        }

        return 0;
    }

    private static async Task<int> DoneAsync(TaxBearDbContext db, IReadOnlyList<Guid> ids, TextWriter output, CancellationToken cancellationToken)
    {
        var found = await db.Feedback
            .Where(entry => ids.Contains(entry.Id))
            .Select(entry => new { entry.Id, entry.Status })
            .ToDictionaryAsync(entry => entry.Id, entry => entry.Status, cancellationToken);
        var unknown = ids.Where(id => !found.ContainsKey(id)).ToList();
        if (unknown.Count > 0)
        {
            foreach (var id in unknown)
            {
                output.WriteLine($"Keine Meldung mit der ID {id:D}.");
            }

            output.WriteLine("Nichts geändert.");
            return 1;
        }

        await db.Feedback
            .Where(entry => ids.Contains(entry.Id) && entry.Status == FeedbackStatus.New)
            .ExecuteUpdateAsync(setters => setters.SetProperty(entry => entry.Status, FeedbackStatus.Done), cancellationToken);
        foreach (var id in ids)
        {
            output.WriteLine(found[id] == FeedbackStatus.Done ? $"Schon erledigt: {id:D}" : $"Erledigt: {id:D}");
        }

        return 0;
    }

    private static string Heading(IReadOnlyList<FeedbackRow> entries, bool all)
    {
        if (!all)
        {
            return entries.Count switch
            {
                0 => "Keine neuen Meldungen.",
                1 => "1 neue Meldung.",
                var count => $"{count} neue Meldungen.",
            };
        }

        var fresh = entries.Count(entry => entry.Status == FeedbackStatus.New);
        return entries.Count switch
        {
            0 => "Keine Meldungen.",
            1 => $"1 Meldung, davon {fresh} neu.",
            var count => $"{count} Meldungen, davon {fresh} neu.",
        };
    }

    // Zeitpunkt in UTC: Im Image sind keine Zeitzonen-Daten gesichert (Entscheidungsprotokoll vom 2026-12-15, Task 5.2).
    private static string Details(FeedbackRow entry, bool all)
    {
        var parts = new List<string>
        {
            entry.CreatedAt.UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC",
            $"Steuerjahr {entry.Year}",
            entry.Kind switch
            {
                FeedbackKind.Wrong => "Fehler",
                FeedbackKind.Missing => "Abzug fehlt",
                _ => "Andere",
            },
        };
        if (entry.RuleId is not null)
        {
            parts.Add(Printable(entry.RuleId));
        }

        if (all && entry.Status == FeedbackStatus.Done)
        {
            parts.Add("erledigt");
        }

        return string.Join(" · ", parts);
    }

    /// <summary>
    /// Maskiert Steuerzeichen ausser Zeilenumbruch und Tabulator sowie Zeichen, die die Schreibrichtung ändern, als
    /// <c>\uXXXX</c>: Ein Text aus dem Formular darf das Terminal nicht steuern und nicht anders zeigen, als er ist.
    /// </summary>
    internal static string Printable(string text)
    {
        var result = new StringBuilder(text.Length);
        foreach (var character in text)
        {
            if ((char.IsControl(character) && character is not '\n' and not '\t') || ChangesDirection(character))
            {
                result.Append(CultureInfo.InvariantCulture, $"\\u{(int)character:X4}");
            }
            else
            {
                result.Append(character);
            }
        }

        return result.ToString();
    }

    // U+200E und U+200F (Markierungen), U+202A bis U+202E (Einbettungen), U+2066 bis U+2069 (Isolierungen).
    private static bool ChangesDirection(char character) =>
        character is '‎' or '‏' or (>= '‪' and <= '‮') or (>= '⁦' and <= '⁩');

    private sealed record Command(bool All, IReadOnlyList<Guid> Ids);
}
