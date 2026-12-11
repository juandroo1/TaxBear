using System.Globalization;

namespace TaxBear.Domain;

/// <summary>Bezug eines Abzugs, eines Parameters oder einer Ergebniszeile (plan.md, Abschnitt 3, «Regeln»).</summary>
public enum ScopeKind
{
    Household,
    Person,
    Child,
    SupportedPerson,
}

/// <summary>Namen der Bezüge im Katalog und in den Fallbeispielen.</summary>
public static class ScopeKinds
{
    public static NameTable<ScopeKind> Names { get; } = new(
        (ScopeKind.Household, "household"),
        (ScopeKind.Person, "person"),
        (ScopeKind.Child, "child"),
        (ScopeKind.SupportedPerson, "supported_person"));
}

/// <summary>
/// Bezug einer Ergebniszeile: der Haushalt oder die n-te steuerpflichtige Person, das n-te Kind bzw. die n-te unterstützte
/// Person. <see cref="Number"/> zählt ab 1, beim Haushalt ist sie 0. Geschrieben wie in den Fallbeispielen:
/// <c>household</c>, <c>person:1</c>, <c>child:2</c>, <c>supported_person:1</c>.
/// </summary>
public readonly record struct Scope
{
    private Scope(ScopeKind kind, int number)
    {
        Kind = kind;
        Number = number;
    }

    public static Scope Household => default;

    public ScopeKind Kind { get; }

    public int Number { get; }

    public static Scope Person(int number) => Of(ScopeKind.Person, number);

    public static Scope Child(int number) => Of(ScopeKind.Child, number);

    public static Scope SupportedPerson(int number) => Of(ScopeKind.SupportedPerson, number);

    public static Scope Of(ScopeKind kind, int number)
    {
        if (kind == ScopeKind.Household ? number != 0 : number < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(number), number, "Der Haushalt hat die Nummer 0, alle anderen zählen ab 1.");
        }

        return new Scope(kind, number);
    }

    public static bool TryParse(string? text, out Scope scope)
    {
        scope = default;
        if (text is null)
        {
            return false;
        }

        var separator = text.IndexOf(':', StringComparison.Ordinal);
        if (separator < 0)
        {
            return text == ScopeKinds.Names.NameOf(ScopeKind.Household);
        }

        if (!ScopeKinds.Names.TryParse(text[..separator], out var kind)
            || kind == ScopeKind.Household
            || !int.TryParse(text.AsSpan(separator + 1), NumberStyles.None, CultureInfo.InvariantCulture, out var number)
            || number < 1
            || text[separator + 1] == '0')
        {
            return false;
        }

        scope = new Scope(kind, number);
        return true;
    }

    public static Scope Parse(string text) =>
        TryParse(text, out var scope)
            ? scope
            : throw new FormatException($"«{text}» ist kein Bezug; erwartet household, person:1, child:1 oder supported_person:1.");

    public override string ToString() =>
        Kind == ScopeKind.Household
            ? ScopeKinds.Names.NameOf(Kind)
            : string.Create(CultureInfo.InvariantCulture, $"{ScopeKinds.Names.NameOf(Kind)}:{Number}");
}
