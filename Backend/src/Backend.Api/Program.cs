using System.Reflection;
using System.Text.Json.Serialization;
using Backend.Agent;
using Backend.Api.Endpoints.Internal;
using Backend.Api.Errors;
using Backend.Api.Hosting;
using Backend.Api.Localization;
using Backend.Application;
using Backend.Infrastructure.Agent;
using Backend.Infrastructure.DataProtection;
using Backend.Infrastructure.Embeddings;
using Backend.Infrastructure.HealthChecks;
using Backend.Infrastructure.Identity;
using Backend.Infrastructure.Llm;
using Backend.Infrastructure.ObjectStorage;
using Backend.Infrastructure.Observability;
using Backend.Infrastructure.Persistence;
using Backend.Infrastructure.RealTime;
using Backend.Infrastructure.Retrieval;
using Backend.Infrastructure.Usage;

const string ServiceName = "api";
const string OpenApiDocumentGenerator = "GetDocument.Insider";

var builder = WebApplication.CreateBuilder(args);

builder.AddObservability(ServiceName);
builder.Services.AddForwardedScheme();
builder.Services.AddSupportedLanguages();
builder.Services.AddErrorHandling();
builder.Services.AddApplication();
builder.Services.AddAccountLinks();
builder.Services.AddCurrentUser();
builder.Services.AddIdentityAccounts();
builder.Services.AddPersistence();
builder.Services.AddObjectStorage();
builder.Services.AddLlmModelCatalog();
builder.Services.AddLlm();
builder.Services.AddEmbeddings();
builder.Services.AddRetrieval();
builder.Services.AddAgent();
builder.Services.AddAgentCheckpoints();
builder.Services.AddTenantUsageMeter();
builder.Services.AddRealTime();
if (Assembly.GetEntryAssembly()?.GetName().Name != OpenApiDocumentGenerator)
{
    builder.AddDataProtectionKeys();
}
builder.Services.AddProbes();
builder.Services.ConfigureHttpJsonOptions(
    options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddInternalApiOpenApi();
builder.Services.AddInternalApiAntiforgery();

var app = builder.Build();

app.UseForwardedHeaders();
app.UseRequestLogging();
app.UseAuthentication();
app.UseRequestLocalization();
app.UseExceptionHandler();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint($"/openapi/{InternalApi.DocumentName}.json", "Internal API"));
}

app.MapProbes();
app.MapInternalApi();
app.MapHub<DocumentsHub>(DocumentsHub.Path).RequireAuthorization(Policies.TenantMember);

app.Run();
