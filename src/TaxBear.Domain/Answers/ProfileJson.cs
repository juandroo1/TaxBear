using System.Text.Json;

namespace TaxBear.Domain.Answers;

/// <summary>Fehler beim Lesen eines Profils: JSON-Pointer und Meldung.</summary>
public sealed record ProfileIssue(string Pointer, string Message);

/// <summary>Das gelesene Profil und die Fehler; bei Fehlern fehlen die betroffenen Antworten im Profil.</summary>
public sealed record ProfileReadResult(TaxpayerProfile Profile, IReadOnlyList<ProfileIssue> Issues);

/// <summary>
/// Liest und schreibt ein Profil im Format der Fallbeispiele (plan.md, Abschnitt 4, «Fallbeispiele»): die Felder des
/// Haushalts ohne <c>household.</c>, Listen als Einträge mit den Feldern ihres Teils. <c>unknown</c> heisst «weiss nicht»,
/// ein fehlendes Feld «nicht gefragt», eine fehlende Liste «keine Einträge». Berechnete Felder stehen nicht im Profil. Im
/// selben Format speichert der Fragebogen die Antworten im Browser (Entscheidungsprotokoll vom 2026-12-14, Task 3.2).
/// </summary>
public static class ProfileJson
{
    public const string UnknownValue = "unknown";

    /// <summary>
    /// Schreibt das Profil als Objekt: Felder in der Reihenfolge des Antwortmodells, ohne «nicht gefragt», ohne berechnete
    /// Felder und ohne leere Listen. <see cref="Read"/> liest es ohne Fehler zurück, wenn das Profil gültig ist.
    /// </summary>
    public static void Write(Utf8JsonWriter writer, TaxpayerProfile profile)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(profile);

        WriteEntity(writer, ScopeKind.Household, profile);
    }

    /// <summary>Das Profil als JSON-Text ohne Einrückung, wie <see cref="Write(Utf8JsonWriter, TaxpayerProfile)"/>.</summary>
    public static string Write(TaxpayerProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var buffer = new System.Buffers.ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            Write(writer, profile);
        }

        return System.Text.Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    private static void WriteEntity(Utf8JsonWriter writer, ScopeKind kind, object entity)
    {
        writer.WriteStartObject();
        foreach (var field in AnswerModel.FieldsOf(kind).Where(field => !field.IsDerived))
        {
            // Nur berechnete Felder brauchen das Steuerjahr; sie stehen nicht im Profil.
            var value = field.Read(entity, taxYear: 0);
            if (value.State == AnswerState.NotAsked || (field.Kind == FieldKind.List && value.AsItems().Count == 0))
            {
                continue;
            }

            writer.WritePropertyName(field.Name);
            WriteValue(writer, field, value);
        }

        writer.WriteEndObject();
    }

    private static void WriteValue(Utf8JsonWriter writer, FieldDefinition field, FieldValue value)
    {
        if (value.State == AnswerState.Unknown)
        {
            writer.WriteStringValue(UnknownValue);
            return;
        }

        switch (field.Kind)
        {
            case FieldKind.YesNo:
                writer.WriteBooleanValue(value.AsYesNo());
                break;
            case FieldKind.Choice:
                writer.WriteStringValue(value.AsChoice());
                break;
            case FieldKind.MultiChoice:
                writer.WriteStartArray();
                foreach (var name in value.AsMultiChoice())
                {
                    writer.WriteStringValue(name);
                }

                writer.WriteEndArray();
                break;
            case FieldKind.List:
                writer.WriteStartArray();
                foreach (var item in value.AsItems())
                {
                    WriteEntity(writer, field.ItemKind!.Value, item);
                }

                writer.WriteEndArray();
                break;
            default:
                writer.WriteNumberValue(value.AsNumber());
                break;
        }
    }

    public static ProfileReadResult Read(JsonElement element)
    {
        var issues = new List<ProfileIssue>();
        if (element.ValueKind != JsonValueKind.Object)
        {
            issues.Add(new ProfileIssue(string.Empty, "Das Profil muss ein Objekt mit den Feldern des Haushalts sein."));
            return new ProfileReadResult(new TaxpayerProfile(), issues);
        }

        var profile = (TaxpayerProfile)ReadEntity(ScopeKind.Household, element, string.Empty, issues);
        return new ProfileReadResult(profile, issues);
    }

    private static object ReadEntity(ScopeKind kind, JsonElement element, string pointer, List<ProfileIssue> issues)
    {
        var entity = AnswerModel.Create(kind);
        var prefix = ScopeKinds.Names.NameOf(kind);
        foreach (var property in element.EnumerateObject())
        {
            var path = $"{prefix}.{property.Name}";
            var location = $"{pointer}/{Escape(property.Name)}";
            var field = AnswerModel.Find(path);
            if (field is null)
            {
                issues.Add(new ProfileIssue(location, $"Das Feld «{path}» gibt es im Antwortmodell nicht."));
            }
            else if (field.IsDerived)
            {
                issues.Add(new ProfileIssue(location, $"Das Feld «{path}» wird aus {string.Join(", ", field.DependsOn)} berechnet und steht nicht im Profil."));
            }
            else if (ReadValue(field, property.Value, location, issues) is { } value)
            {
                entity = field.Write(entity, value);
            }
        }

        foreach (var list in AnswerModel.FieldsOf(kind).Where(field => field.Kind == FieldKind.List))
        {
            var count = list.Read(entity, taxYear: 0).AsItems().Count;
            if (count < list.MinItems)
            {
                issues.Add(new ProfileIssue(pointer, $"Das Feld «{list.Path}» braucht mindestens {list.MinItems} Eintrag."));
            }
        }

        return entity;
    }

    private static FieldValue? ReadValue(FieldDefinition field, JsonElement value, string pointer, List<ProfileIssue> issues)
    {
        if (value.ValueKind == JsonValueKind.String && value.GetString() == UnknownValue)
        {
            if (field.Kind != FieldKind.List)
            {
                return FieldValue.Unknown;
            }

            issues.Add(new ProfileIssue(pointer, $"Eine Liste kennt kein «{UnknownValue}»; ohne Einträge ist «{field.Path}» leer."));
            return null;
        }

        if (value.ValueKind == JsonValueKind.Null)
        {
            issues.Add(new ProfileIssue(pointer, $"Der Wert von «{field.Path}» ist leer. Lass das Feld weg (nicht gefragt) oder schreib {UnknownValue}."));
            return null;
        }

        var result = field.Kind switch
        {
            FieldKind.YesNo => value.ValueKind switch
            {
                JsonValueKind.True => FieldValue.YesNo(true),
                JsonValueKind.False => FieldValue.YesNo(false),
                _ => (FieldValue?)null,
            },
            FieldKind.Choice => value.ValueKind == JsonValueKind.String && field.Values.Contains(value.GetString()!, StringComparer.Ordinal)
                ? FieldValue.Choice(value.GetString()!)
                : null,
            FieldKind.MultiChoice => ReadMultiChoice(field, value),
            FieldKind.Number or FieldKind.Amount or FieldKind.Year =>
                value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out var number) && field.Limits.Contains(number)
                    ? FieldValue.Number(number)
                    : null,
            FieldKind.List => ReadList(field, value, pointer, issues),
            _ => null,
        };

        if (result is null && field.Kind != FieldKind.List)
        {
            issues.Add(new ProfileIssue(pointer, $"«{field.Path}» erwartet {Expected(field)}."));
        }

        return result;
    }

    private static FieldValue? ReadMultiChoice(FieldDefinition field, JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var names = new List<string>();
        foreach (var item in value.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String
                || !field.Values.Contains(item.GetString()!, StringComparer.Ordinal)
                || names.Contains(item.GetString()!, StringComparer.Ordinal))
            {
                return null;
            }

            names.Add(item.GetString()!);
        }

        return names.Count >= field.MinValues ? FieldValue.MultiChoice(names) : null;
    }

    private static FieldValue? ReadList(FieldDefinition field, JsonElement value, string pointer, List<ProfileIssue> issues)
    {
        var itemKind = field.ItemKind!.Value;
        if (value.ValueKind != JsonValueKind.Array)
        {
            issues.Add(new ProfileIssue(pointer, $"«{field.Path}» erwartet eine Liste von Einträgen mit den Feldern von {ScopeKinds.Names.NameOf(itemKind)}."));
            return null;
        }

        var items = new List<object>();
        var index = 0;
        foreach (var item in value.EnumerateArray())
        {
            var location = $"{pointer}/{index++}";
            if (item.ValueKind != JsonValueKind.Object)
            {
                issues.Add(new ProfileIssue(location, $"Ein Eintrag von «{field.Path}» ist ein Objekt mit den Feldern von {ScopeKinds.Names.NameOf(itemKind)}; ohne Antworten schreib {{}}."));
                continue;
            }

            items.Add(ReadEntity(itemKind, item, location, issues));
        }

        if (field.MaxItems is { } max && items.Count > max)
        {
            issues.Add(new ProfileIssue(pointer, $"«{field.Path}» hat höchstens {max} Einträge."));
        }

        return FieldValue.Items(items);
    }

    private static string Expected(FieldDefinition field) => field.Kind switch
    {
        FieldKind.YesNo => $"true, false oder {UnknownValue}",
        FieldKind.Choice => $"einen der Werte {string.Join(", ", field.Values)} oder {UnknownValue}",
        FieldKind.MultiChoice => field.MinValues > 0
            ? $"eine Liste mit mindestens {field.MinValues} Wert, ohne Wiederholungen, aus {string.Join(", ", field.Values)} oder {UnknownValue}"
            : $"eine Liste ohne Wiederholungen aus {string.Join(", ", field.Values)} oder {UnknownValue}",
        _ => $"{field.Limits.Describe(field.Kind)} oder {UnknownValue}",
    };

    private static string Escape(string name) => name.Replace("~", "~0", StringComparison.Ordinal).Replace("/", "~1", StringComparison.Ordinal);
}
