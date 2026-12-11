namespace TaxBear.Domain;

/// <summary>
/// Feste Zuordnung von Werten zu ihren Namen im Katalog und in den Fallbeispielen (snake_case). Ohne Reflection, damit
/// Trimming im Browser nichts bricht (CLAUDE.md, Code-Konventionen).
/// </summary>
public sealed class NameTable<T>
    where T : struct
{
    private readonly (T Value, string Name)[] entries;

    public NameTable(params (T Value, string Name)[] entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        for (var index = 0; index < entries.Length; index++)
        {
            for (var earlier = 0; earlier < index; earlier++)
            {
                if (EqualityComparer<T>.Default.Equals(entries[index].Value, entries[earlier].Value)
                    || string.Equals(entries[index].Name, entries[earlier].Name, StringComparison.Ordinal))
                {
                    throw new ArgumentException($"Der Eintrag «{entries[index].Name}» kommt doppelt vor.", nameof(entries));
                }
            }
        }

        this.entries = entries;
        Names = [.. entries.Select(entry => entry.Name)];
        Values = [.. entries.Select(entry => entry.Value)];
    }

    /// <summary>Alle Namen in fester Reihenfolge.</summary>
    public IReadOnlyList<string> Names { get; }

    /// <summary>Alle Werte in derselben Reihenfolge wie <see cref="Names"/>.</summary>
    public IReadOnlyList<T> Values { get; }

    public string NameOf(T value)
    {
        foreach (var entry in entries)
        {
            if (EqualityComparer<T>.Default.Equals(entry.Value, value))
            {
                return entry.Name;
            }
        }

        throw new ArgumentOutOfRangeException(nameof(value), value, "Für diesen Wert gibt es keinen Namen.");
    }

    public bool TryParse(string? name, out T value)
    {
        foreach (var entry in entries)
        {
            if (string.Equals(entry.Name, name, StringComparison.Ordinal))
            {
                value = entry.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    public T Parse(string name) =>
        TryParse(name, out var value)
            ? value
            : throw new FormatException($"Den Wert «{name}» gibt es nicht. Erlaubt: {string.Join(", ", Names)}.");
}
