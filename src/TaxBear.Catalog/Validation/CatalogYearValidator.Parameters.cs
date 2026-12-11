using System.Globalization;
using System.Text.Json;

using TaxBear.Catalog.Model;

namespace TaxBear.Catalog.Validation;

/// <summary>Parameter <c>parameters.&lt;steuerhoheit&gt;.yaml</c>.</summary>
internal sealed partial class CatalogYearValidator
{
    private const string MonthDayUnit = "month_day";

    /// <summary>Einheiten, deren Wert eine ganze Zahl ist.</summary>
    private static readonly string[] IntegerUnits = ["calendar_year", "count", "level"];

    /// <summary>Einheiten der Art <c>date</c>; nur sie gehören zu dieser Art.</summary>
    private static readonly string[] DateUnits = [MonthDayUnit, "calendar_year"];

    private void CheckParameters(string jurisdiction, CatalogFile<ParametersDocument> file)
    {
        if (file.Document is not { } document)
        {
            return;
        }

        var keys = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < document.Parameters.Count; index++)
        {
            var parameter = document.Parameters[index];
            var pointer = CatalogFile<ParametersDocument>.Pointer("parameters", index);

            if (!keys.Add(parameter.Key))
            {
                Report(file, $"{pointer}/key", $"Der Schlüssel «{parameter.Key}» kommt mehrfach vor.");
            }

            ResolveSource(file, $"{pointer}/source", parameter.Source, [jurisdiction]);
            CheckValue(file, pointer, parameter);
            CheckKindAndUnit(file, pointer, parameter);
        }
    }

    private void CheckValue(CatalogFile<ParametersDocument> file, string pointer, ParameterEntry parameter)
    {
        if (parameter.Value is not { } value)
        {
            return;
        }

        if (parameter.Unit == MonthDayUnit)
        {
            if (value.ValueKind != JsonValueKind.String
                || !DateOnly.TryParseExact($"2000{value.GetString()![1..]}", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            {
                Report(file, $"{pointer}/value", "Bei der Einheit month_day steht der Wert als gültiges --MM-TT in Anführungszeichen, z. B. \"--03-31\".");
            }
        }
        else if (value.ValueKind != JsonValueKind.Number)
        {
            Report(file, $"{pointer}/value", "Der Wert ist eine Zahl ohne Anführungszeichen.");
        }
        else if (IntegerUnits.Contains(parameter.Unit, StringComparer.Ordinal) && value.GetDecimal() % 1 != 0)
        {
            Report(file, $"{pointer}/value", $"Bei der Einheit {parameter.Unit} ist der Wert eine ganze Zahl.");
        }
    }

    private void CheckKindAndUnit(CatalogFile<ParametersDocument> file, string pointer, ParameterEntry parameter)
    {
        var problem = parameter switch
        {
            { Kind: "date" } when !DateUnits.Contains(parameter.Unit, StringComparer.Ordinal) =>
                "Zur Art date gehören die Einheiten month_day und calendar_year.",
            _ when DateUnits.Contains(parameter.Unit, StringComparer.Ordinal) && parameter.Kind != "date" =>
                $"Die Einheit {parameter.Unit} gehört zur Art date.",
            { Kind: "percent", Unit: not "percent" } => "Zur Art percent gehört die Einheit percent.",
            { Kind: "age_limit", Unit: not "years" } => "Zur Art age_limit gehört die Einheit years.",
            _ => null,
        };

        if (problem is not null)
        {
            Report(file, $"{pointer}/unit", problem);
        }
    }
}
