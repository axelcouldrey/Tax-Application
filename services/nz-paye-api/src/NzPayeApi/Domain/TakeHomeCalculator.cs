using Microsoft.Extensions.Options;

namespace NzPayeApi.Domain;

/// <summary>
/// Calculates take-home pay. Pure logic with no web or I/O code, so it can be
/// unit tested on its own. Mirrors src/lib/calculateTakeHome.ts in the front
/// end until the front end calls this API (#31).
/// </summary>
public sealed class TakeHomeCalculator(IOptions<TaxRules> options)
{
    private readonly TaxRules _rules = options.Value;

    public TakeHomeBreakdown Calculate(decimal annualSalary, bool hasStudentLoan, decimal kiwiSaverRate)
    {
        var incomeTax = CalculateProgressiveTax(annualSalary);

        var accLevy = Math.Min(annualSalary, _rules.AccLevy.MaximumLiableEarnings) * _rules.AccLevy.Rate;

        var paye = incomeTax + accLevy;

        var studentLoan = hasStudentLoan
            ? Math.Max(0, annualSalary - _rules.StudentLoan.AnnualRepaymentThreshold) * _rules.StudentLoan.RepaymentRate
            : 0;

        var kiwiSaver = annualSalary * kiwiSaverRate;

        var annualTakeHome = annualSalary - paye - studentLoan - kiwiSaver;

        // Work in full precision, then round each figure once at the end, so
        // rounding errors don't build up between steps.
        return new TakeHomeBreakdown(
            AnnualSalary: RoundToCents(annualSalary),
            IncomeTax: RoundToCents(incomeTax),
            AccLevy: RoundToCents(accLevy),
            Paye: RoundToCents(paye),
            StudentLoan: RoundToCents(studentLoan),
            KiwiSaver: RoundToCents(kiwiSaver),
            AnnualTakeHome: RoundToCents(annualTakeHome),
            MonthlyTakeHome: RoundToCents(annualTakeHome / 12),
            WeeklyTakeHome: RoundToCents(annualTakeHome / 52));
    }

    private decimal CalculateProgressiveTax(decimal annualSalary)
    {
        var remainingIncome = annualSalary;
        var previousLimit = 0m;
        var totalTax = 0m;

        foreach (var bracket in _rules.IncomeTaxBrackets)
        {
            if (remainingIncome <= 0)
            {
                break;
            }

            // A null upper limit is the top bracket, with no cap.
            var bracketSize = bracket.UpTo is { } limit ? limit - previousLimit : decimal.MaxValue;
            var taxableInBracket = Math.Min(remainingIncome, bracketSize);

            totalTax += taxableInBracket * bracket.Rate;
            remainingIncome -= taxableInBracket;
            previousLimit = bracket.UpTo ?? previousLimit;
        }

        return totalTax;
    }

    // Money uses decimal, not double, so 0.1 + 0.2 is exactly 0.3.
    // Midpoints round away from zero (2.345 -> 2.35), as people expect for money.
    private static decimal RoundToCents(decimal amount) =>
        Math.Round(amount, 2, MidpointRounding.AwayFromZero);
}

public sealed record TakeHomeBreakdown(
    decimal AnnualSalary,
    decimal IncomeTax,
    decimal AccLevy,
    decimal Paye,
    decimal StudentLoan,
    decimal KiwiSaver,
    decimal AnnualTakeHome,
    decimal MonthlyTakeHome,
    decimal WeeklyTakeHome);
