using System.Text.Json.Nodes;

using TaxBear.Catalog.Fingerprints;
using TaxBear.Catalog.Model;

namespace TaxBear.Catalog.Validation;

/// <summary>
/// Verifizierungsvermerke: Der Fingerprint muss zum aktuellen Stand passen (AK-6.4), ein Parameter braucht einen Wert,
/// und das Datum liegt weder in der Zukunft noch vor dem Abruf einer verwendeten Quelle.
/// </summary>
internal sealed partial class CatalogYearValidator
{
    private void CheckVerifications()
    {
        foreach (var (jurisdiction, file) in parameters.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            for (var index = 0; index < (file.Document?.Parameters.Count ?? 0); index++)
            {
                var parameter = file.Document!.Parameters[index];
                AddEntry(
                    file,
                    EntryFingerprint.ParameterType,
                    jurisdiction,
                    parameter.Key,
                    CatalogFile<ParametersDocument>.Pointer("parameters", index),
                    file.Entry("parameters", index),
                    parameter.Verified,
                    hasValue: parameter.Value is not null,
                    []);
            }
        }

        for (var index = 0; index < (deductions?.Document?.Deductions.Count ?? 0); index++)
        {
            var deduction = deductions!.Document!.Deductions[index];
            string[] used =
            [
                .. deduction.Jurisdictions
                    .OrderBy(pair => pair.Key, StringComparer.Ordinal)
                    .SelectMany(pair => (pair.Value.Parameters ?? []).Select(key => $"{pair.Key}:{key}")),
            ];
            AddEntry(
                deductions,
                EntryFingerprint.DeductionType,
                null,
                deduction.Id,
                CatalogFile<DeductionsDocument>.Pointer("deductions", index),
                deductions.Entry("deductions", index),
                deduction.Verified,
                hasValue: true,
                used);
        }
    }

    private void AddEntry<T>(
        CatalogFile<T> file,
        string type,
        string? jurisdiction,
        string id,
        string pointer,
        JsonObject? node,
        Verification? verified,
        bool hasValue,
        IReadOnlyList<string> usedParameters)
        where T : class
    {
        var ids = node is null ? [] : EntryFingerprint.SourceIds(node);
        var resolved = ids.Where(register.ContainsKey).Select(sourceId => register[sourceId]).ToList();
        var complete = node is not null && sources?.Document is not null && resolved.Count == ids.Count;
        var fingerprint = complete ? EntryFingerprint.Compute(type, taxYear, jurisdiction, node!, resolved) : null;

        var state = verified is null ? VerificationState.Unverified : VerificationState.Verified;
        if (verified is not null)
        {
            var problems = VerificationProblems(verified, fingerprint, hasValue, resolved, type, jurisdiction, id).ToList();
            foreach (var (field, message) in problems)
            {
                Report(file, $"{pointer}/verified{field}", message, CatalogIssueCode.Verification);
            }

            // Ohne Fingerprint fehlt eine Quelle; das ist schon gemeldet und macht den Vermerk ebenfalls ungültig.
            if (problems.Count > 0 || fingerprint is null)
            {
                state = VerificationState.Invalid;
            }
        }

        var position = file.Yaml?.PositionOf(pointer);
        entries.Add(new VerifiableEntry(
            type, jurisdiction, id, file.Path, position?.Line ?? 0, fingerprint, verified, state, hasValue, resolved, usedParameters));
    }

    private IEnumerable<(string Field, string Message)> VerificationProblems(
        Verification verified,
        Fingerprint? fingerprint,
        bool hasValue,
        IReadOnlyList<SourceEntry> used,
        string type,
        string? jurisdiction,
        string id)
    {
        if (!hasValue)
        {
            yield return (string.Empty, "Ein Parameter ohne Wert kann nicht verifiziert sein.");
        }

        if (fingerprint is not null && fingerprint.Value != verified.Fingerprint)
        {
            var command = $"catalog fingerprint {taxYear} {jurisdiction ?? type} {id}";
            yield return ("/fingerprint",
                "Die Verifizierung ist ungültig: Der Eintrag oder eine seiner Quellen hat sich seit der Prüfung geändert. "
                + $"Nach erneuter Prüfung den neuen Fingerprint mit «{command}» holen.");
        }

        if (!TryParseDate(verified.At, out var at))
        {
            yield return ("/at", $"{verified.At} ist kein gültiges Datum.");
            yield break;
        }

        if (IsInFuture(at))
        {
            yield return ("/at", $"Das Datum der Verifizierung {verified.At} liegt in der Zukunft.");
        }

        foreach (var source in used)
        {
            if (TryParseDate(source.Retrieved, out var retrieved) && at < retrieved)
            {
                yield return ("/at", $"Das Datum der Verifizierung {verified.At} liegt vor dem Abruf der Quelle «{source.Id}» am {source.Retrieved}.");
            }
        }
    }
}
