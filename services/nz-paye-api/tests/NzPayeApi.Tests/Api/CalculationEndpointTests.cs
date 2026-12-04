using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace NzPayeApi.Tests.Api;

/// <summary>
/// Integration tests: start the real API in memory and call it over HTTP,
/// checking it behaves as services/nz-paye-api/openapi.yaml says.
/// </summary>
public class CalculationEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Valid_request_returns_200_with_the_breakdown()
    {
        var response = await PostJson("""
            { "annualSalary": 80000, "hasStudentLoan": false, "kiwiSaverRate": 0.035 }
            """);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(59_522.50m, body.GetProperty("annualTakeHome").GetDecimal());
        Assert.Equal(4_960.21m, body.GetProperty("monthlyTakeHome").GetDecimal());
        Assert.Equal(1_144.66m, body.GetProperty("weeklyTakeHome").GetDecimal());
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(10_000_001)]
    public async Task Salary_out_of_range_returns_400_problem_details(decimal salary)
    {
        var response = await PostJson($$"""
            { "annualSalary": {{salary}}, "hasStudentLoan": false, "kiwiSaverRate": 0.035 }
            """);

        var errors = await AssertValidationProblem(response);
        Assert.True(errors.TryGetProperty("annualSalary", out _));
    }

    [Fact]
    public async Task Unapproved_kiwisaver_rate_returns_400_problem_details()
    {
        var response = await PostJson("""
            { "annualSalary": 80000, "hasStudentLoan": false, "kiwiSaverRate": 0.05 }
            """);

        var errors = await AssertValidationProblem(response);
        Assert.True(errors.TryGetProperty("kiwiSaverRate", out _));
    }

    [Theory]
    // A required field is missing.
    [InlineData("""{ "annualSalary": 80000, "hasStudentLoan": false }""")]
    // An unknown field is sent (the contract says additionalProperties: false).
    [InlineData("""{ "annualSalary": 80000, "hasStudentLoan": false, "kiwiSaverRate": 0.035, "bonus": 1 }""")]
    // A field has the wrong type.
    [InlineData("""{ "annualSalary": "lots", "hasStudentLoan": false, "kiwiSaverRate": 0.035 }""")]
    // The body isn't valid JSON at all.
    [InlineData("""{ "annualSalary": """)]
    // A tiny negative salary that decimal would round to 0. Found by the
    // contract tests; this keeps the bug from coming back.
    [InlineData("""{ "annualSalary": -1.401298464324817e-45, "hasStudentLoan": false, "kiwiSaverRate": 0.035 }""")]
    public async Task Malformed_request_returns_400_problem_details(string json)
    {
        var response = await PostJson(json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task Health_endpoints_return_200(string path)
    {
        var response = await _client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private Task<HttpResponseMessage> PostJson(string json) =>
        _client.PostAsync("/v1/calculations", new StringContent(json, Encoding.UTF8, "application/json"));

    private static async Task<JsonElement> AssertValidationProblem(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(400, body.GetProperty("status").GetInt32());
        return body.GetProperty("errors");
    }
}
