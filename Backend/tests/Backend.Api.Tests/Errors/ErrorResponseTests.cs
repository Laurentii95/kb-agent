using System.Net;
using System.Text.Json;
using AwesomeAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Backend.Api.Tests.Errors;

public sealed class ErrorResponseTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string TraceIdPattern = "^[0-9a-f]{32}$";

    [Fact]
    public async Task Returns_the_invalid_fields_in_the_caller_language_when_validation_fails()
    {
        var (status, problem) = await GetAsync(TestEndpointsStartupFilter.ValidationErrorPath, "it-IT");

        status.Should().Be(HttpStatusCode.BadRequest);
        problem.GetProperty("code").GetString().Should().Be("common.validation_failed");
        problem.GetProperty("title").GetString().Should().Be("La richiesta non è valida.");
        problem.GetProperty("detail").GetString().Should().Be("Uno o più campi non sono validi.");
        problem.GetProperty("errors").GetProperty("address.street")[0].GetString()
            .Should().Be("Uno o più campi non sono validi.");
        problem.GetProperty("traceId").GetString().Should().MatchRegex(TraceIdPattern);
    }

    [Fact]
    public async Task Returns_the_status_and_code_of_the_error_when_an_expected_error_occurs()
    {
        var (status, problem) = await GetAsync(TestEndpointsStartupFilter.ConflictPath, "de");

        status.Should().Be(HttpStatusCode.Conflict);
        problem.GetProperty("code").GetString().Should().Be(TestEndpointsStartupFilter.ConflictCode);
        problem.GetProperty("title").GetString().Should().Be("Die Anfrage steht im Konflikt mit dem aktuellen Zustand.");
    }

    [Fact]
    public async Task Returns_english_texts_when_the_caller_language_is_not_supported()
    {
        var (_, problem) = await GetAsync(TestEndpointsStartupFilter.ConflictPath, "fr-FR");

        problem.GetProperty("title").GetString().Should().Be("The request conflicts with the current state.");
    }

    [Fact]
    public async Task Returns_a_generic_problem_without_internal_details_when_an_exception_is_thrown()
    {
        var (status, problem) = await GetAsync(TestEndpointsStartupFilter.ThrowPath, "es");

        status.Should().Be(HttpStatusCode.InternalServerError);
        problem.GetProperty("code").GetString().Should().Be("common.unexpected_error");
        problem.GetProperty("title").GetString().Should().Be("Se ha producido un error inesperado.");
        problem.GetProperty("traceId").GetString().Should().MatchRegex(TraceIdPattern);
        problem.GetRawText().Should().NotContain(TestEndpointsStartupFilter.ExceptionCanary);
    }

    private async Task<(HttpStatusCode Status, JsonElement Problem)> GetAsync(string path, string language)
    {
        using var client = factory
            .WithWebHostBuilder(builder => builder.ConfigureServices(
                services => services.AddSingleton<IStartupFilter, TestEndpointsStartupFilter>()))
            .CreateClient();
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd(language);

        using var response = await client.GetAsync(path, TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        return (response.StatusCode, JsonDocument.Parse(body).RootElement.Clone());
    }
}
