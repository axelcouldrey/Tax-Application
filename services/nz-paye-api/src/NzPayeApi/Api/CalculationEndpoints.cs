using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;
using NzPayeApi.Domain;

namespace NzPayeApi.Api;

/// <summary>
/// HTTP endpoints for take-home pay calculations. Each one must match
/// services/nz-paye-api/openapi.yaml, which is the contract.
/// </summary>
public static class CalculationEndpoints
{
    // From the contract: annualSalary minimum 0, maximum 10000000.
    private const decimal MaximumAnnualSalary = 10_000_000m;

    public static IEndpointRouteBuilder MapCalculationEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/v1/calculations", CreateCalculation)
            .WithName("createCalculation")
            .WithTags("Calculations");

        return app;
    }

    private static Results<Ok<CalculationResult>, ValidationProblem> CreateCalculation(
        CalculationRequest request,
        TakeHomeCalculator calculator,
        IOptions<TaxRules> rules)
    {
        var errors = Validate(request, rules.Value);
        if (errors.Count > 0)
        {
            // 400 with a Problem Details body, as the contract defines.
            return TypedResults.ValidationProblem(errors);
        }

        var breakdown = calculator.Calculate(request.AnnualSalary, request.HasStudentLoan, request.KiwiSaverRate);

        return TypedResults.Ok(CalculationResult.From(breakdown));
    }

    private static Dictionary<string, string[]> Validate(CalculationRequest request, TaxRules rules)
    {
        var errors = new Dictionary<string, string[]>();

        if (request.AnnualSalary is < 0 or > MaximumAnnualSalary)
        {
            errors["annualSalary"] = [$"annualSalary must be between 0 and {MaximumAnnualSalary:0}."];
        }

        if (!rules.KiwiSaver.Rates.Contains(request.KiwiSaverRate))
        {
            var allowed = string.Join(", ", rules.KiwiSaver.Rates);
            errors["kiwiSaverRate"] = [$"kiwiSaverRate must be one of: {allowed}."];
        }

        return errors;
    }
}

/// <summary>
/// The request body. Every field is required and unknown fields are rejected,
/// matching "required" and "additionalProperties: false" in the contract.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CalculationRequest
{
    [JsonConverter(typeof(ExactDecimalConverter))]
    public required decimal AnnualSalary { get; init; }

    public required bool HasStudentLoan { get; init; }

    public required decimal KiwiSaverRate { get; init; }
}

/// <summary>The response body: the CalculationResult schema in the contract.</summary>
public sealed record CalculationResult(
    decimal AnnualSalary,
    decimal IncomeTax,
    decimal AccLevy,
    decimal Paye,
    decimal StudentLoan,
    decimal KiwiSaver,
    decimal AnnualTakeHome,
    decimal MonthlyTakeHome,
    decimal WeeklyTakeHome)
{
    public static CalculationResult From(TakeHomeBreakdown b) => new(
        b.AnnualSalary,
        b.IncomeTax,
        b.AccLevy,
        b.Paye,
        b.StudentLoan,
        b.KiwiSaver,
        b.AnnualTakeHome,
        b.MonthlyTakeHome,
        b.WeeklyTakeHome);
}
