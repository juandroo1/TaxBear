namespace TaxBear.Domain.Parameters;

/// <summary>Art eines Parameters (<c>kind</c> in parameters.&lt;steuerhoheit&gt;.yaml).</summary>
public enum ParameterKind
{
    Cap,
    Flat,
    Min,
    Rate,
    Percent,
    AgeLimit,
    Threshold,
    Step,
    Duration,
    Count,
    Date,
}

/// <summary>Namen der Arten im Katalog.</summary>
public static class ParameterKinds
{
    public static NameTable<ParameterKind> Names { get; } = new(
        (ParameterKind.Cap, "cap"),
        (ParameterKind.Flat, "flat"),
        (ParameterKind.Min, "min"),
        (ParameterKind.Rate, "rate"),
        (ParameterKind.Percent, "percent"),
        (ParameterKind.AgeLimit, "age_limit"),
        (ParameterKind.Threshold, "threshold"),
        (ParameterKind.Step, "step"),
        (ParameterKind.Duration, "duration"),
        (ParameterKind.Count, "count"),
        (ParameterKind.Date, "date"));
}
