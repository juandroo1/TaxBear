using TaxBear.Domain.Parameters;

namespace TaxBear.Domain.Answers;

/// <summary>
/// Ein Feld im Register <see cref="AnswerModel"/>: Pfad wie in questions.yaml und den Fallbeispielen
/// (<c>household.marital_status</c>, <c>child.birth_year</c>), Art, erlaubte Werte und Zugriff ohne Reflection.
/// Berechnete Felder (z. B. <c>child.age</c>) lassen sich nur lesen; Bedingungen dürfen sie verwenden.
/// </summary>
public abstract class FieldDefinition
{
    private protected FieldDefinition(ScopeKind owner, string name, FieldKind kind, string description)
    {
        Owner = owner;
        Name = name;
        Kind = kind;
        Description = description;
        Path = $"{ScopeKinds.Names.NameOf(owner)}.{name}";
    }

    /// <summary>Teil des Antwortmodells, zu dem das Feld gehört.</summary>
    public ScopeKind Owner { get; }

    /// <summary>Name ohne Teil, z. B. <c>birth_year</c>.</summary>
    public string Name { get; }

    /// <summary>Pfad, z. B. <c>child.birth_year</c>.</summary>
    public string Path { get; }

    public FieldKind Kind { get; }

    /// <summary>Beschreibung für die Fallbeispiele (Schema und Feldliste); kein Text für Nutzer.</summary>
    public string Description { get; }

    /// <summary>Einheit eines Feldes mit Zahlen, falls es sich mit Parametern vergleichen lässt.</summary>
    public virtual Unit? Unit => null;

    /// <summary>Grenzen eines Feldes mit Zahlen; Fallbeispiele und Eingaben einer Frage bleiben darin (Entscheidungsprotokoll vom 2026-12-12).</summary>
    public virtual NumberLimits Limits => default;

    /// <summary>Erlaubte Werte einer Auswahl oder Mehrfachauswahl.</summary>
    public virtual IReadOnlyList<string> Values => [];

    /// <summary>
    /// Mindestanzahl Werte einer beantworteten Mehrfachauswahl, z. B. 1 bei der Erwerbssituation, weil immer eine ihrer
    /// Antworten zutrifft (Entscheidungsprotokoll vom 2026-12-14, Task 3.2).
    /// </summary>
    public virtual int MinValues => 0;

    /// <summary>Teil des Antwortmodells, zu dem die Einträge einer Liste gehören.</summary>
    public virtual ScopeKind? ItemKind => null;

    /// <summary>Mindestanzahl Einträge einer Liste.</summary>
    public virtual int MinItems => 0;

    /// <summary>Höchstanzahl Einträge einer Liste, falls begrenzt.</summary>
    public virtual int? MaxItems => null;

    /// <summary>Berechnet die Domain das Feld aus anderen Feldern?</summary>
    public virtual bool IsDerived => false;

    /// <summary>Felder, aus denen ein berechnetes Feld entsteht.</summary>
    public virtual IReadOnlyList<string> DependsOn => [];

    /// <summary>Zahl, Betrag oder Jahr, auch berechnet.</summary>
    public bool IsNumeric => Kind is FieldKind.Number or FieldKind.Amount or FieldKind.Year;

    /// <summary>Liest das Feld aus einem Teil des Antwortmodells; das Steuerjahr brauchen nur berechnete Felder.</summary>
    public abstract FieldValue Read(object entity, int taxYear);

    /// <summary>Gibt den Teil mit dem neuen Wert zurück; das Original bleibt unverändert.</summary>
    public abstract object Write(object entity, FieldValue value);

    public override string ToString() => Path;
}
