using System.Text;

using TaxBear.Domain.Answers;
using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Tests.Properties;

/// <summary>
/// Zufällige Profile aus dem Register des Antwortmodells, für die Eigenschaftstests (Task 2.11, Entscheidungsprotokoll
/// vom 2026-12-13). Jedes Feld ist zufällig «nicht gefragt», «weiss nicht» oder ein Wert innerhalb seiner Grenzen;
/// berechnete Felder bleiben leer, Listen sind nie «weiss nicht». Wie im Fragebogen gibt es zwei Personen nur bei
/// Verheirateten. Zahlen treffen oft die Werte der Parameter des Steuerjahrs mit gleicher Einheit und ihre Nachbarn,
/// damit die Grenzen der Regeln geprüft werden. Gleicher Startwert, gleiches Profil.
/// </summary>
internal sealed class RandomProfiles
{
    private const string MaritalStatus = "household.marital_status";
    private const string Married = "married";

    private readonly Random random;
    private readonly int taxYear;
    private readonly IReadOnlyDictionary<Unit, decimal[]> boundaries;
    private readonly double answered;
    private readonly double unknown;

    private RandomProfiles(int seed, int taxYear, TaxYearParameters parameters)
    {
        random = new Random(seed);
        this.taxYear = taxYear;
        boundaries = parameters.Parameters
            .Where(parameter => parameter.Number is not null)
            .GroupBy(parameter => parameter.Unit)
            .ToDictionary(
                group => group.Key,
                group => group.SelectMany(parameter => new[] { parameter.Number!.Value - 1, parameter.Number!.Value, parameter.Number!.Value + 1 })
                    .Distinct()
                    .Order()
                    .ToArray());

        // Je Profil ein anderer Anteil beantworteter Felder: von knapp bis fast vollständig ausgefüllt.
        answered = 0.3 + (random.NextDouble() * 0.65);
        unknown = random.NextDouble() * 0.15;
    }

    /// <summary>Das Profil zum Startwert.</summary>
    public static TaxpayerProfile Create(int seed, int taxYear, TaxYearParameters parameters) =>
        new RandomProfiles(seed, taxYear, parameters).Household();

    /// <summary>Alle Antworten ausser «nicht gefragt», eine je Zeile, z. B. «person:1 person.employment = [employed_main]».</summary>
    public static string Describe(TaxpayerProfile profile, int taxYear)
    {
        var text = new StringBuilder();
        Describe(text, "household", profile, ScopeKind.Household, taxYear);
        foreach (var list in AnswerModel.FieldsOf(ScopeKind.Household).Where(field => field.Kind == FieldKind.List))
        {
            var kind = list.ItemKind!.Value;
            var items = AnswerModel.Items(profile, kind);
            for (var index = 0; index < items.Count; index++)
            {
                Describe(text, Scope.Of(kind, index + 1).ToString(), items[index], kind, taxYear);
            }
        }

        return text.ToString();
    }

    private static void Describe(StringBuilder text, string scope, object entity, ScopeKind kind, int taxYear)
    {
        foreach (var field in AnswerModel.FieldsOf(kind).Where(field => !field.IsDerived && field.Kind != FieldKind.List))
        {
            var value = field.Read(entity, taxYear);
            if (value.State != AnswerState.NotAsked)
            {
                text.Append("    ").Append(scope).Append(' ').Append(field.Path).Append(" = ").Append(value).AppendLine();
            }
        }
    }

    private TaxpayerProfile Household()
    {
        var household = Fill(AnswerModel.Create(ScopeKind.Household), ScopeKind.Household);
        var status = AnswerModel.Find(MaritalStatus)!.Read(household, taxYear);
        var married = status.State == AnswerState.Answered && status.AsChoice() == Married;
        foreach (var list in AnswerModel.FieldsOf(ScopeKind.Household).Where(field => field.Kind == FieldKind.List))
        {
            var kind = list.ItemKind!.Value;
            var count = kind == ScopeKind.Person ? (married ? 2 : 1) : random.Next(list.MinItems, (list.MaxItems ?? 3) + 1);
            household = list.Write(household, FieldValue.Items([.. Enumerable.Range(0, count).Select(_ => Fill(AnswerModel.Create(kind), kind))]));
        }

        return (TaxpayerProfile)household;
    }

    private object Fill(object entity, ScopeKind kind)
    {
        foreach (var field in AnswerModel.FieldsOf(kind).Where(field => !field.IsDerived && field.Kind != FieldKind.List))
        {
            entity = field.Write(entity, Value(field));
        }

        return entity;
    }

    private FieldValue Value(FieldDefinition field)
    {
        var roll = random.NextDouble();
        if (roll >= answered + unknown)
        {
            return FieldValue.NotAsked;
        }

        if (roll >= answered)
        {
            return FieldValue.Unknown;
        }

        return field.Kind switch
        {
            FieldKind.YesNo => FieldValue.YesNo(random.Next(2) == 0),
            FieldKind.Choice => FieldValue.Choice(field.Values[random.Next(field.Values.Count)]),
            FieldKind.MultiChoice => MultiChoice(field),
            FieldKind.Year => FieldValue.Number(Year(field)),
            FieldKind.Number or FieldKind.Amount => FieldValue.Number(Number(field)),
            _ => throw new ArgumentOutOfRangeException(nameof(field), field.Kind, field.Path),
        };
    }

    /// <summary>Jeder Wert mit 30 % Wahrscheinlichkeit, aber mindestens so viele, wie das Feld verlangt.</summary>
    private FieldValue MultiChoice(FieldDefinition field)
    {
        var names = field.Values.Where(_ => random.NextDouble() < 0.3).ToList();
        while (names.Count < field.MinValues)
        {
            var name = field.Values[random.Next(field.Values.Count)];
            if (!names.Contains(name, StringComparer.Ordinal))
            {
                names.Add(name);
            }
        }

        return FieldValue.MultiChoice([.. field.Values.Where(names.Contains)]);
    }

    /// <summary>Geburtsjahre bis zum Steuerjahr, andere Jahre auch danach (z. B. das Jahr des Referenzalters).</summary>
    private decimal Year(FieldDefinition field)
    {
        var (low, high) = field.Name == "birth_year" ? (taxYear - 100, taxYear) : (taxYear - 50, taxYear + 50);
        return Clamp(field, random.Next(low, high + 1));
    }

    private decimal Number(FieldDefinition field)
    {
        var unit = field.Unit;
        var limits = field.Limits;
        decimal value;
        if (unit is { } known && boundaries.TryGetValue(known, out var candidates) && random.NextDouble() < 0.35)
        {
            value = candidates[random.Next(candidates.Length)];
        }
        else if (unit == Unit.Chf)
        {
            value = random.NextDouble() switch
            {
                < 0.15 => 0,
                < 0.40 => Uniform(1_000),
                < 0.75 => Uniform(30_000),
                < 0.97 => Uniform(250_000),
                _ => Uniform(2_000_000),
            };
        }
        else
        {
            var high = limits.Maximum ?? unit switch
            {
                Unit.Level => 12,
                Unit.Count => 6,
                Unit.Decibel => 120,
                _ => 200,
            };
            value = (limits.Minimum ?? 0) + Uniform(high - (limits.Minimum ?? 0));
        }

        // Ohne Untergrenze, z. B. der Verlust aus selbständiger Erwerbstätigkeit, auch negativ.
        if (limits.Minimum is null && random.NextDouble() < 0.25)
        {
            value = -value;
        }

        return Clamp(field, value);
    }

    /// <summary>Gleichverteilt von 0 bis <paramref name="high"/>, oft ganze Franken, sonst mit Rappen.</summary>
    private decimal Uniform(decimal high)
    {
        var value = (decimal)random.NextDouble() * high;
        return random.NextDouble() < 0.7 ? Math.Round(value) : Math.Round(value, 2);
    }

    private static decimal Clamp(FieldDefinition field, decimal value)
    {
        var limits = field.Limits;
        if (limits.Integer)
        {
            value = Math.Round(value);
        }

        value = Math.Max(value, limits.Minimum ?? value);
        value = Math.Min(value, limits.Maximum ?? value);
        return limits.Contains(value)
            ? value
            : throw new InvalidOperationException($"{field.Path}: {value} liegt ausserhalb von {limits.Describe(field.Kind)}.");
    }
}
