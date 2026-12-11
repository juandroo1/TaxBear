using System.Text.Json;

using TaxBear.Catalog.Model;

namespace TaxBear.Catalog.Validation;

/// <summary>
/// Kennzeichnung der Angaben, die nur für einen Teil der Steuerhoheiten ihres Abzugs bzw. Postens gelten (<c>comparison</c>;
/// Entscheidungsprotokoll vom 2026-12-11, Task 1.8c).
/// </summary>
internal sealed partial class CatalogYearValidator
{
    /// <summary>
    /// Prüft <c>comparison</c> einer Angabe: Das Feld steht genau dann, wenn die Angabe nur für einen Teil der Steuerhoheiten
    /// gilt, und eine einseitige Angabe nennt nur Quellen ihrer Steuerhoheiten. Zurück kommt die Angabe für die Prüfungen über
    /// die ganze Liste; <see cref="ComparedStatement.Comparison"/> ist dort nur gesetzt, wenn die Angabe nur für einen Teil gilt.
    /// </summary>
    private ComparedStatement CheckComparison(
        string pointer,
        LocalizedText text,
        IReadOnlyList<string>? own,
        string? comparison,
        IReadOnlyList<SourceReference> sources,
        IReadOnlyCollection<string> applicable,
        IReadOnlyCollection<string> parent)
    {
        // Fremde Steuerhoheiten meldet schon CheckStatementJurisdictions; die Angabe löst hier keine Folgefehler aus.
        if (own is not null && applicable.Count != own.Count)
        {
            return new ComparedStatement(text, applicable, null);
        }

        if (own is null || applicable.Count >= parent.Count)
        {
            if (comparison is not null)
            {
                Report(
                    deductions!,
                    $"{pointer}/comparison",
                    "comparison steht nur bei Angaben, die nicht für alle Steuerhoheiten ihres Abzugs bzw. Postens gelten.");
            }

            return new ComparedStatement(text, applicable, null);
        }

        if (comparison is null)
        {
            Report(deductions!, pointer, $"Die Angabe gilt nur für {Quoted(applicable)}; comparison fehlt: difference, one_sided oder equivalent.");
        }
        else if (comparison == StatementComparison.OneSided)
        {
            CheckOneSidedSources($"{pointer}/sources", sources, applicable);
        }

        return new ComparedStatement(text, applicable, comparison);
    }

    /// <summary>
    /// Eine einseitige Angabe stützt sich nur auf Quellen ihrer Seite. Die Seite ergibt sich aus dem Präfix der Quellen-ID
    /// (<c>be-</c> Kanton, <c>ch-</c> Bund, wie der Herausgeber), nicht aus den Steuerhoheiten im Register. Unbekannte Quellen und
    /// Quellen, die laut Register für keine Steuerhoheit der Angabe gelten, meldet schon CheckSourceReferences.
    /// </summary>
    private void CheckOneSidedSources(string pointer, IReadOnlyList<SourceReference> sources, IReadOnlyCollection<string> jurisdictions)
    {
        for (var index = 0; index < sources.Count; index++)
        {
            var id = sources[index].Source;
            var separator = id.IndexOf('-', StringComparison.Ordinal);
            var side = separator > 0 ? id[..separator] : id;
            if (!jurisdictions.Contains(side, StringComparer.Ordinal)
                && register.TryGetValue(id, out var source)
                && source.Jurisdictions.Intersect(jurisdictions, StringComparer.Ordinal).Any())
            {
                Report(
                    deductions!,
                    $"{pointer}/{index}/source",
                    $"Eine einseitige Angabe (comparison: one_sided) nennt nur Quellen von {Quoted(jurisdictions)}; «{id}» ist laut Präfix eine Quelle von «{side}».");
            }
        }
    }

    /// <summary>Prüfungen über eine Liste von Angaben, nachdem jede einzeln geprüft ist.</summary>
    private void CheckComparedStatements(string pointer, IReadOnlyList<ComparedStatement> statements, IReadOnlyCollection<string> parent)
    {
        CheckEquivalentGroups(pointer, statements, parent);
        CheckTwins(pointer, statements);
    }

    /// <summary>
    /// Gleichwertige Angaben stehen direkt hintereinander, ohne gemeinsame Steuerhoheit und zusammen für alle Steuerhoheiten des
    /// Abzugs bzw. Postens; so zeigt die App sie nebeneinander.
    /// </summary>
    private void CheckEquivalentGroups(string pointer, IReadOnlyList<ComparedStatement> statements, IReadOnlyCollection<string> parent)
    {
        var index = 0;
        while (index < statements.Count)
        {
            if (statements[index].Comparison != StatementComparison.Equivalent)
            {
                index++;
                continue;
            }

            var covered = new HashSet<string>(statements[index].Jurisdictions, StringComparer.Ordinal);
            var next = index + 1;
            while (!covered.IsSupersetOf(parent)
                && next < statements.Count
                && statements[next].Comparison == StatementComparison.Equivalent
                && !covered.Overlaps(statements[next].Jurisdictions))
            {
                covered.UnionWith(statements[next].Jurisdictions);
                next++;
            }

            if (covered.IsSupersetOf(parent))
            {
                index = next;
                continue;
            }

            Report(
                deductions!,
                $"{pointer}/{index}/comparison",
                $"Zur gleichwertigen Angabe (comparison: equivalent) fehlt direkt davor oder danach das Gegenstück für {Quoted(parent.Where(jurisdiction => !covered.Contains(jurisdiction)))}.");
            index++;
        }
    }

    /// <summary>
    /// Zwei Angaben ohne gemeinsame Steuerhoheit, die bis auf die Steuerhoheit ihrer Platzhalter gleich lauten, sind gleichwertig,
    /// wenn kein Wert abweicht (leere Werte zählen nicht), sonst ein Unterschied.
    /// </summary>
    private void CheckTwins(string pointer, IReadOnlyList<ComparedStatement> statements)
    {
        for (var left = 0; left < statements.Count; left++)
        {
            for (var right = left + 1; right < statements.Count; right++)
            {
                var first = statements[left];
                var second = statements[right];
                if (first.Comparison is null
                    || second.Comparison is null
                    || first.Jurisdictions.Intersect(second.Jurisdictions, StringComparer.Ordinal).Any()
                    || !string.Equals(WithoutJurisdictions(first.Text.De), WithoutJurisdictions(second.Text.De), StringComparison.Ordinal))
                {
                    continue;
                }

                var differing = DifferingPlaceholder(first.Text.De, second.Text.De);
                CheckTwin($"{pointer}/{left}", first, $"{pointer}/{right}", second, differing);
                CheckTwin($"{pointer}/{right}", second, $"{pointer}/{left}", first, differing);
            }
        }
    }

    private void CheckTwin(string pointer, ComparedStatement statement, string otherPointer, ComparedStatement other, string? differing)
    {
        if (differing is not null && statement.Comparison != StatementComparison.Difference)
        {
            Report(
                deductions!,
                $"{pointer}/comparison",
                $"Die Angabe lautet gleich wie {otherPointer} für {Quoted(other.Jurisdictions)}, der Wert von «{differing}» weicht aber ab; das ist ein Unterschied (comparison: difference).");
        }
        else if (differing is null && statement.Comparison != StatementComparison.Equivalent)
        {
            Report(
                deductions!,
                $"{pointer}/comparison",
                $"Die Angabe lautet gleich wie {otherPointer} für {Quoted(other.Jurisdictions)}, und kein Wert weicht ab; sie ist gleichwertig (comparison: equivalent).");
        }
    }

    /// <summary>Schlüssel des ersten Platzhalters, dessen Werte in den beiden gleich lautenden Texten abweichen.</summary>
    private string? DifferingPlaceholder(string first, string second)
    {
        var left = Placeholder().Matches(first);
        var right = Placeholder().Matches(second);
        for (var index = 0; index < left.Count && index < right.Count; index++)
        {
            var key = left[index].Groups["key"].Value;
            var same = DifferenceNote.SameValue(
                ParameterValue(left[index].Groups["jurisdiction"].Value, key),
                ParameterValue(right[index].Groups["jurisdiction"].Value, key));
            if (same == false)
            {
                return key;
            }
        }

        return null;
    }

    private JsonElement? ParameterValue(string jurisdiction, string key) =>
        parameters.TryGetValue(jurisdiction, out var file) && file.Document is { } document
            ? document.Parameters.FirstOrDefault(parameter => parameter.Key == key)?.Value
            : null;

    /// <summary>Text mit Platzhaltern ohne Steuerhoheit, z. B. «bis {zuschlag}» für «bis {be:zuschlag}».</summary>
    private static string WithoutJurisdictions(string text) =>
        Placeholder().Replace(text, match => $"{{{match.Groups["key"].Value}}}");

    private static string Quoted(IEnumerable<string> jurisdictions) =>
        string.Join(", ", jurisdictions.Select(jurisdiction => $"«{jurisdiction}»"));

    /// <summary>Angabe einer Liste mit ihren gültigen Steuerhoheiten, für die Prüfungen über die ganze Liste.</summary>
    private sealed record ComparedStatement(LocalizedText Text, IReadOnlyCollection<string> Jurisdictions, string? Comparison);
}
