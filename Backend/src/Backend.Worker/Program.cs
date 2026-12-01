using Backend.Application;
using Backend.Application.Documents.FailDocumentIngestion;
using Backend.Application.Documents.IngestDocument;
using Backend.Application.Emails.SendEmail;
using Backend.Infrastructure.Email;
using Backend.Infrastructure.Embeddings;
using Backend.Infrastructure.HealthChecks;
using Backend.Infrastructure.Identity;
using Backend.Infrastructure.Ingestion;
using Backend.Infrastructure.ObjectStorage;
using Backend.Infrastructure.Observability;
using Backend.Infrastructure.Persistence;
using Backend.Infrastructure.Queue;
using Backend.Infrastructure.RealTime;
using Backend.Worker.Jobs;

const string ServiceName = "worker";

var builder = WebApplication.CreateBuilder(args);

builder.AddObservability(ServiceName);
builder.Services.AddApplication(jobHandlers: true);
builder.Services.AddCurrentUser();
builder.Services.AddPersistence();
builder.Services.AddObjectStorage();
builder.Services.AddEmail();
builder.Services.AddEmbeddings();
builder.Services.AddIngestion();
builder.Services.AddRealTime();
builder.Services.AddJobConsumer();
builder.Services.AddJob<SendEmailCommand>();
builder.Services.AddJob<IngestDocumentCommand, FailDocumentIngestionCommand>();
builder.Services.AddHostedService<JobProcessor>();
builder.Services.AddProbes();

var app = builder.Build();

app.MapProbes();

app.Run();
