using Backend.Api.Endpoints.Internal;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInternalApiOpenApi();

var app = builder.Build();

// The internal API is not documented publicly: its document and Swagger UI exist only for local development.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint($"/openapi/{InternalApi.DocumentName}.json", "Internal API"));
}

app.MapInternalApi();

app.Run();
