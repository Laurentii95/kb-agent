using Backend.Api.Endpoints.Internal;
using Backend.Infrastructure.Observability;

const string ServiceName = "api";

var builder = WebApplication.CreateBuilder(args);

builder.AddObservability(ServiceName);
builder.Services.AddInternalApiOpenApi();

var app = builder.Build();

app.UseRequestLogging();

// The internal API is not documented publicly: its document and Swagger UI exist only for local development.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint($"/openapi/{InternalApi.DocumentName}.json", "Internal API"));
}

app.MapInternalApi();

app.Run();
