using Backend.Application;
using Backend.Infrastructure.HealthChecks;
using Backend.Infrastructure.Identity;
using Backend.Infrastructure.Observability;
using Backend.Infrastructure.Persistence;
using Backend.Infrastructure.Queue;
using Backend.Worker.Jobs;

const string ServiceName = "worker";

var builder = WebApplication.CreateBuilder(args);

builder.AddObservability(ServiceName);
builder.Services.AddApplication();
builder.Services.AddCurrentUser();
builder.Services.AddPersistence();
builder.Services.AddJobConsumer();
builder.Services.AddHostedService<JobProcessor>();
builder.Services.AddProbes();

var app = builder.Build();

app.MapProbes();

app.Run();
