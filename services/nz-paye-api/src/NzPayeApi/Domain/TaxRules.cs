namespace NzPayeApi.Domain;

/// <summary>
/// Tax rates and thresholds for one tax year, loaded from tax-rules.json.
/// Validated at startup, so the service refuses to start with bad rules
/// rather than returning wrong answers.
/// </summary>
public sealed class TaxRules
{
    public const string SectionName = "TaxRules";

    public string TaxYear { get; set; } = "";

    public List<TaxBracket> IncomeTaxBrackets { get; set; } = [];

    public AccLevyRules AccLevy { get; set; } = new();

    public StudentLoanRules StudentLoan { get; set; } = new();

    public KiwiSaverRules KiwiSaver { get; set; } = new();

    /// <summary>Returns every problem with the rules; empty means valid.</summary>
    public IReadOnlyList<string> Validate()
    {
        var problems = new List<string>();

        if (string.IsNullOrWhiteSpace(TaxYear))
        {
            problems.Add("TaxYear is required.");
        }

        if (IncomeTaxBrackets.Count == 0)
        {
            problems.Add("At least one income tax bracket is required.");
        }

        for (var i = 0; i < IncomeTaxBrackets.Count; i++)
        {
            var bracket = IncomeTaxBrackets[i];
            var isLast = i == IncomeTaxBrackets.Count - 1;

            if (!IsRate(bracket.Rate))
            {
                problems.Add($"Bracket {i + 1} rate must be between 0 and 1.");
            }

            // Only the top bracket is open-ended.
            if (isLast && bracket.UpTo is not null)
            {
                problems.Add("The last bracket must have no UpTo limit.");
            }

            if (!isLast && bracket.UpTo is null)
            {
                problems.Add($"Bracket {i + 1} needs an UpTo limit.");
            }

            if (i > 0 && bracket.UpTo is not null
                && IncomeTaxBrackets[i - 1].UpTo is { } previous
                && bracket.UpTo <= previous)
            {
                problems.Add($"Bracket {i + 1} UpTo must be higher than bracket {i}.");
            }
        }

        if (!IsRate(AccLevy.Rate) || AccLevy.MaximumLiableEarnings <= 0)
        {
            problems.Add("AccLevy needs a rate between 0 and 1 and a positive maximum.");
        }

        if (!IsRate(StudentLoan.RepaymentRate) || StudentLoan.AnnualRepaymentThreshold < 0)
        {
            problems.Add("StudentLoan needs a rate between 0 and 1 and a non-negative threshold.");
        }

        if (KiwiSaver.Rates.Count == 0 || !KiwiSaver.Rates.All(IsRate))
        {
            problems.Add("KiwiSaver needs at least one rate, each between 0 and 1.");
        }

        return problems;
    }

    private static bool IsRate(decimal rate) => rate is >= 0 and <= 1;
}

public sealed class TaxBracket
{
    /// <summary>Upper limit of the bracket; null for the top bracket.</summary>
    public decimal? UpTo { get; set; }

    public decimal Rate { get; set; }
}

public sealed class AccLevyRules
{
    public decimal Rate { get; set; }

    public decimal MaximumLiableEarnings { get; set; }
}

public sealed class StudentLoanRules
{
    public decimal AnnualRepaymentThreshold { get; set; }

    public decimal RepaymentRate { get; set; }
}

public sealed class KiwiSaverRules
{
    public List<decimal> Rates { get; set; } = [];
}
