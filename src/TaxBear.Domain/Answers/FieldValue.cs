using System.Globalization;

namespace TaxBear.Domain.Answers;

/// <summary>
/// Wert eines Feldes in einheitlicher Form, für Bedingungen und das Lesen von Profilen: Ja/Nein, Name einer Auswahl, Namen
/// einer Mehrfachauswahl, Zahl (auch Betrag und Jahr) oder die Einträge einer Liste. Listen sind immer beantwortet; ohne
/// Einträge sind sie leer.
/// </summary>
public readonly struct FieldValue : IEquatable<FieldValue>
{
    private readonly Payload payload;
    private readonly bool flag;
    private readonly decimal number;
    private readonly object? reference;

    private FieldValue(AnswerState state, Payload payload, bool flag = false, decimal number = 0, object? reference = null)
    {
        State = state;
        this.payload = payload;
        this.flag = flag;
        this.number = number;
        this.reference = reference;
    }

    private enum Payload : byte
    {
        None,
        YesNo,
        Choice,
        MultiChoice,
        Number,
        Items,
    }

    public static FieldValue NotAsked => default;

    public static FieldValue Unknown { get; } = new(AnswerState.Unknown, Payload.None);

    public AnswerState State { get; }

    public static FieldValue YesNo(bool value) => new(AnswerState.Answered, Payload.YesNo, flag: value);

    public static FieldValue Choice(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return new(AnswerState.Answered, Payload.Choice, reference: name);
    }

    public static FieldValue MultiChoice(IReadOnlyList<string> names)
    {
        ArgumentNullException.ThrowIfNull(names);
        return new(AnswerState.Answered, Payload.MultiChoice, reference: names);
    }

    public static FieldValue Number(decimal value) => new(AnswerState.Answered, Payload.Number, number: value);

    public static FieldValue Items(IReadOnlyList<object> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        return new(AnswerState.Answered, Payload.Items, reference: items);
    }

    public static bool operator ==(FieldValue left, FieldValue right) => left.Equals(right);

    public static bool operator !=(FieldValue left, FieldValue right) => !left.Equals(right);

    public bool AsYesNo() => payload == Payload.YesNo ? flag : throw Mismatch("Ja/Nein");

    public string AsChoice() => payload == Payload.Choice ? (string)reference! : throw Mismatch("Auswahl");

    public IReadOnlyList<string> AsMultiChoice() => payload == Payload.MultiChoice ? (IReadOnlyList<string>)reference! : throw Mismatch("Mehrfachauswahl");

    public decimal AsNumber() => payload == Payload.Number ? number : throw Mismatch("Zahl");

    public IReadOnlyList<object> AsItems() => payload == Payload.Items ? (IReadOnlyList<object>)reference! : throw Mismatch("Liste");

    public bool Equals(FieldValue other) =>
        State == other.State
        && payload == other.payload
        && payload switch
        {
            Payload.YesNo => flag == other.flag,
            Payload.Choice => string.Equals((string)reference!, (string)other.reference!, StringComparison.Ordinal),
            Payload.MultiChoice => ((IReadOnlyList<string>)reference!).SequenceEqual((IReadOnlyList<string>)other.reference!, StringComparer.Ordinal),
            Payload.Number => number == other.number,
            Payload.Items => ((IReadOnlyList<object>)reference!).SequenceEqual((IReadOnlyList<object>)other.reference!),
            _ => true,
        };

    public override bool Equals(object? obj) => obj is FieldValue other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(State, payload, flag, number);

    public override string ToString() => (State, payload) switch
    {
        (AnswerState.NotAsked, _) => "not asked",
        (AnswerState.Unknown, _) => "unknown",
        (_, Payload.YesNo) => flag ? "true" : "false",
        (_, Payload.Choice) => (string)reference!,
        (_, Payload.MultiChoice) => $"[{string.Join(", ", (IReadOnlyList<string>)reference!)}]",
        (_, Payload.Number) => number.ToString(CultureInfo.InvariantCulture),
        _ => string.Create(CultureInfo.InvariantCulture, $"{((IReadOnlyList<object>)reference!).Count} Einträge"),
    };

    private InvalidOperationException Mismatch(string expected) =>
        new($"Erwartet: {expected}; der Wert ist {(State == AnswerState.Answered ? payload.ToString() : ToString())}.");
}
