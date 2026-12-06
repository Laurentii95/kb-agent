using Backend.Agent.Evaluation;
using Backend.Infrastructure.Embeddings;
using Backend.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

const string LoggingSection = "Logging";

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, keyPress) =>
{
    keyPress.Cancel = true;
    cancellation.Cancel();
};

await using var embeddingServer = new EmbeddingServer();
await using var postgres = new PostgresFixture();
await embeddingServer.StartAsync(cancellation.Token);
await postgres.InitializeAsync();
var owner = await postgres.CreateTenantAsync();

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    DisableDefaults = true,
    EnvironmentName = Environments.Development,
});
builder.Configuration
    .AddJsonFile(EvaluationPaths.ApiSettings, optional: false)
    .AddJsonFile(EvaluationPaths.Settings, optional: false)
    .AddUserSecrets(typeof(EvaluationRun).Assembly, optional: true)
    .AddInMemoryCollection([new($"{EmbeddingsOptions.SectionName}:{nameof(EmbeddingsOptions.Endpoint)}", embeddingServer.Endpoint)])
    .AddCommandLine(args);
builder.Logging
    .AddConfiguration(builder.Configuration.GetSection(LoggingSection))
    .AddSimpleConsole(console => console.SingleLine = true);
builder.Services.AddEvaluation(postgres, owner);

using var host = builder.Build();
await host.StartAsync(cancellation.Token);
await host.Services.GetRequiredService<EvaluationRun>().RunAsync(cancellation.Token);
await host.StopAsync(cancellation.Token);
