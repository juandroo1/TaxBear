namespace TaxBear.Domain.Answers;

/// <summary>Berechnete Grössen aus Jahren, z. B. ein Alter im Steuerjahr.</summary>
internal static class DerivedAnswers
{
    /// <summary>Steuerjahr minus Jahr; «weiss nicht» und «nicht gefragt» bleiben, was sie sind.</summary>
    public static Answer<int> YearsSince(Answer<int> year, int taxYear) => year.State switch
    {
        AnswerState.Answered => Answer.Of(taxYear - year.Value),
        AnswerState.Unknown => Answer<int>.Unknown,
        _ => Answer<int>.NotAsked,
    };
}
