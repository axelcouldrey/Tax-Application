using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using NzPayeApi.Domain;

namespace NzPayeApi.Tests.Domain;

/// <summary>
/// Unit tests for the calculation itself, using the real tax-rules.json.
/// Expected figures are worked out by hand from the IRD rates.
/// </summary>
public class TakeHomeCalculatorTests
{
    private readonly TakeHomeCalculator _calculator = new(Options.Create(LoadRules()));

    [Fact]
    public void Matches_the_example_in_the_api_contract()
    {
        // The 80,000 example in openapi.yaml must stay true.
        var result = _calculator.Calculate(80_000m, hasStudentLoan: false, kiwiSaverRate: 0.035m);

        Assert.Equal(new TakeHomeBreakdown(
            AnnualSalary: 80_000m,
            IncomeTax: 16_277.50m,
            AccLevy: 1_400.00m,
            Paye: 17_677.50m,
            StudentLoan: 0m,
            KiwiSaver: 2_800.00m,
            AnnualTakeHome: 59_522.50m,
            MonthlyTakeHome: 4_960.21m,
            WeeklyTakeHome: 1_144.66m), result);
    }

    [Fact]
    public void Zero_salary_has_no_deductions()
    {
        var result = _calculator.Calculate(0m, hasStudentLoan: true, kiwiSaverRate: 0.035m);

        Assert.Equal(0m, result.Paye);
        Assert.Equal(0m, result.StudentLoan);
        Assert.Equal(0m, result.KiwiSaver);
        Assert.Equal(0m, result.AnnualTakeHome);
    }

    [Theory]
    // At the top of each bracket, all income is taxed at that bracket's rate or lower.
    [InlineData(15_600, 1_638.00)]
    [InlineData(53_500, 8_270.50)]
    [InlineData(78_100, 15_650.50)]
    [InlineData(180_000, 49_277.50)]
    // One dollar into the next bracket is taxed at the next rate.
    [InlineData(15_601, 1_638.18)]
    [InlineData(180_001, 49_277.89)]
    public void Income_tax_is_progressive_across_brackets(decimal salary, decimal expectedIncomeTax)
    {
        var result = _calculator.Calculate(salary, hasStudentLoan: false, kiwiSaverRate: 0.035m);

        Assert.Equal(expectedIncomeTax, result.IncomeTax);
    }

    [Theory]
    [InlineData(156_641, 2_741.22)]
    [InlineData(200_000, 2_741.22)]
    public void Acc_levy_stops_at_the_maximum_liable_earnings(decimal salary, decimal expectedAccLevy)
    {
        var result = _calculator.Calculate(salary, hasStudentLoan: false, kiwiSaverRate: 0.035m);

        Assert.Equal(expectedAccLevy, result.AccLevy);
    }

    [Theory]
    [InlineData(20_000, 0)]
    [InlineData(24_128, 0)]
    [InlineData(34_128, 1_200.00)]
    public void Student_loan_is_only_repaid_above_the_threshold(decimal salary, decimal expectedRepayment)
    {
        var result = _calculator.Calculate(salary, hasStudentLoan: true, kiwiSaverRate: 0.035m);

        Assert.Equal(expectedRepayment, result.StudentLoan);
    }

    [Fact]
    public void High_salary_with_every_deduction()
    {
        var result = _calculator.Calculate(200_000m, hasStudentLoan: true, kiwiSaverRate: 0.035m);

        Assert.Equal(57_077.50m, result.IncomeTax);
        Assert.Equal(59_818.72m, result.Paye);
        Assert.Equal(21_104.64m, result.StudentLoan);
        Assert.Equal(7_000.00m, result.KiwiSaver);
        Assert.Equal(112_076.64m, result.AnnualTakeHome);
    }

    [Fact]
    public void The_shipped_tax_rules_are_valid()
    {
        Assert.Empty(LoadRules().Validate());
    }

    [Fact]
    public void Rules_with_an_open_ended_bracket_in_the_middle_are_invalid()
    {
        var rules = LoadRules();
        rules.IncomeTaxBrackets[1].UpTo = null;

        Assert.Contains(rules.Validate(), problem => problem.Contains("Bracket 2"));
    }

    private static TaxRules LoadRules()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "tax-rules.json"))
            .Build();

        return configuration.GetSection(TaxRules.SectionName).Get<TaxRules>()
            ?? throw new InvalidOperationException("tax-rules.json has no TaxRules section.");
    }
}
