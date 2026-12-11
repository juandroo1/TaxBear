using System.Globalization;

namespace TaxBear.Domain.Answers;

/// <summary>Zustand einer Antwort (plan.md, Abschnitt 3, «Antworten»).</summary>
public enum AnswerState : byte
{
    /// <summary>Die Frage kam nicht vor, z. B. weil ihre Bedingung nicht erfüllt war.</summary>
    NotAsked,

    /// <summary>«Weiss nicht»; führt zu «Bitte prüfen».</summary>
    Unknown,

    /// <summary>Mit einem Wert beantwortet.</summary>
    Answered,
}

/// <summary>Eine Antwort mit drei Zuständen: nicht gefragt, «weiss nicht» oder ein Wert.</summary>
public readonly struct Answer<T> : IEquatable<Answer<T>>
    where T : struct
{
    private readonly T value;

    private Answer(AnswerState state, T value)
    {
        State = state;
        this.value = value;
    }

    public static Answer<T> NotAsked => default;

    public static Answer<T> Unknown => new(AnswerState.Unknown, default);

    public AnswerState State { get; }

    public bool IsAnswered => State == AnswerState.Answered;

    public bool IsUnknown => State == AnswerState.Unknown;

    public bool IsNotAsked => State == AnswerState.NotAsked;

    /// <summary>Der Wert; nur bei <see cref="AnswerState.Answered"/>.</summary>
    public T Value => IsAnswered ? value : throw new InvalidOperationException($"Die Antwort hat keinen Wert ({State}).");

    /// <summary>Der Wert oder <c>null</c>, wenn die Antwort keinen Wert hat.</summary>
    public T? ValueOrNull => IsAnswered ? value : null;

    public static Answer<T> Of(T value) => new(AnswerState.Answered, value);

    public static bool operator ==(Answer<T> left, Answer<T> right) => left.Equals(right);

    public static bool operator !=(Answer<T> left, Answer<T> right) => !left.Equals(right);

    public bool Equals(Answer<T> other) => State == other.State && EqualityComparer<T>.Default.Equals(value, other.value);

    public override bool Equals(object? obj) => obj is Answer<T> other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(State, value);

    public override string ToString() => State switch
    {
        AnswerState.Answered => string.Create(CultureInfo.InvariantCulture, $"{value}"),
        AnswerState.Unknown => "unknown",
        _ => "not asked",
    };
}

/// <summary>Kurzform für <see cref="Answer{T}.Of"/>.</summary>
public static class Answer
{
    public static Answer<T> Of<T>(T value)
        where T : struct => Answer<T>.Of(value);
}
