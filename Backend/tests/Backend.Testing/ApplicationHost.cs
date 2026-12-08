using System.Security.Claims;
using Backend.Agent;
using Backend.Application;
using Backend.Application.Common.Abstractions;
using Backend.Application.Common.Jobs;
using Backend.Infrastructure.Agent;
using Backend.Infrastructure.Identity;
using Backend.Infrastructure.Ingestion;
using Backend.Infrastructure.Llm;
using Backend.Infrastructure.ObjectStorage;
using Backend.Infrastructure.Persistence;
using Backend.Infrastructure.Retrieval;
using Backend.Infrastructure.Usage;
using MediatR;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;
using Microsoft.Net.Http.Headers;
using Xunit;

namespace Backend.Testing;

/// <summary>
/// The use cases of the API, or the background jobs of the worker, with their real dependencies, run against the shared
/// test database and, when given, the shared test bucket; document status changes are recorded instead of sent, and the
/// agent answers with a scripted model.
/// </summary>
public sealed class ApplicationHost : IAsyncDisposable
{
    /// <summary>The address of the web app the account links of its requests lead to.</summary>
    public const string WebBaseUrl = "https://kb-agent.test/";

    /// <summary>The address of the admin app the account links of its requests lead to.</summary>
    public const string AdminBaseUrl = "https://kb-agent.test/admin/";

    /// <summary>The issuer authenticator apps show next to the accounts.</summary>
    public const string TwoFactorIssuer = "kb-agent.test";

    private readonly ServiceProvider _provider;

    /// <summary>The document status changes notified by the use cases and jobs.</summary>
    public RecordingDocumentStatusNotifier StatusNotifier { get; } = new();

    /// <summary>The LLM client of the use cases, which verifies keys and answers with scripted replies, without calling any provider.</summary>
    public FakeLlmClient LlmClient { get; } = new();

    /// <summary>Creates the host of the use cases or of the background jobs.</summary>
    /// <param name="postgres">The shared test database.</param>
    /// <param name="seaweedFs">The shared test bucket, for the use cases that store files.</param>
    /// <param name="jobEmbeddings">When given, the host runs the background jobs instead of the use cases, with these embeddings.</param>
    /// <param name="loggerFactory">The loggers of the use cases; none when not given.</param>
    public ApplicationHost(
        PostgresFixture postgres,
        SeaweedFsFixture? seaweedFs = null,
        FakeEmbeddingProvider? jobEmbeddings = null,
        ILoggerFactory? loggerFactory = null)
    {
        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = postgres.ApplicationConnectionString,
            ["AccountLinks:WebBaseUrl"] = WebBaseUrl,
            ["AccountLinks:AdminBaseUrl"] = AdminBaseUrl,
            ["TwoFactor:Issuer"] = TwoFactorIssuer,
        };
        if (seaweedFs is not null)
        {
            seaweedFs.AddSettings(settings);
        }

        TestLlmModels.AddSettings(settings);

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddSingleton<IHostEnvironment>(new HostingEnvironment { EnvironmentName = Environments.Development });
        if (loggerFactory is not null)
        {
            services.AddSingleton(loggerFactory);
        }

        services.AddLogging();
        services.AddApplication(jobHandlers: jobEmbeddings is not null);
        services.AddAccountLinks();
        services.AddCurrentUser();
        services.AddPersistence();
        services.AddIdentityAccounts();
        services.AddDataProtection().UseEphemeralDataProtectionProvider();
        services.AddSingleton<IDocumentStatusNotifier>(StatusNotifier);
        services.AddLlmModelCatalog();
        services.AddSingleton<ILlmKeyProtector, LlmKeyProtector>();
        services.AddSingleton<ILlmClient>(LlmClient);
        services.AddSingleton<IEmbeddingProvider>(jobEmbeddings ?? new FakeEmbeddingProvider());
        services.AddRetrieval();
        services.AddAgent();
        services.AddAgentCheckpoints();
        services.AddTenantUsageMeter();
        if (seaweedFs is not null)
        {
            services.AddObjectStorage();
        }

        if (jobEmbeddings is not null)
        {
            services.AddIngestion();
        }

        _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }

    /// <summary>Sends a command or query in a new scope, as a request of an anonymous caller.</summary>
    /// <param name="request">The command or query.</param>
    /// <typeparam name="TResponse">The result of its handler.</typeparam>
    /// <returns>The result of the handler.</returns>
    public async Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request) =>
        (await SendInRequestAsync(request, user: null)).Response;

    /// <summary>Runs a background job in a new scope, outside any HTTP request, as the worker does.</summary>
    /// <param name="job">The job.</param>
    /// <returns>A task completed once the job has run.</returns>
    public async Task RunJobAsync(IJob job)
    {
        await using var scope = _provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ISender>().Send((object)job, TestContext.Current.CancellationToken);
    }

    /// <summary>Sends a command or query in a new scope, within an HTTP request of the given caller.</summary>
    /// <param name="request">The command or query.</param>
    /// <param name="user">The authenticated caller, or <see langword="null"/> for an anonymous one.</param>
    /// <param name="cookiesFrom">A previous request whose response cookies this request sends back, if any.</param>
    /// <typeparam name="TResponse">The result of its handler.</typeparam>
    /// <returns>The result of the handler and the HTTP request, with the cookies it set.</returns>
    public async Task<(TResponse Response, HttpContext HttpContext)> SendInRequestAsync<TResponse>(
        IRequest<TResponse> request, ClaimsPrincipal? user, HttpContext? cookiesFrom = null)
    {
        await using var scope = _provider.CreateAsyncScope();
        var httpContext = StartRequest(scope.ServiceProvider, user, cookiesFrom);
        var response = await scope.ServiceProvider.GetRequiredService<ISender>()
            .Send(request, TestContext.Current.CancellationToken);
        return (response, httpContext);
    }

    /// <summary>Runs an operation with the services of a new scope, as a request of an anonymous caller.</summary>
    /// <param name="operation">The operation.</param>
    /// <typeparam name="TResult">The result of the operation.</typeparam>
    /// <returns>The result of the operation.</returns>
    public async Task<TResult> RunAsync<TResult>(Func<IServiceProvider, Task<TResult>> operation) =>
        (await RunInRequestAsync(operation)).Result;

    /// <summary>Runs an operation with the services of a new scope, within an HTTP request of the given caller.</summary>
    /// <param name="operation">The operation.</param>
    /// <param name="user">The authenticated caller, or <see langword="null"/> for an anonymous one.</param>
    /// <param name="cookiesFrom">A previous request whose response cookies this request sends back, if any.</param>
    /// <typeparam name="TResult">The result of the operation.</typeparam>
    /// <returns>The result of the operation and the HTTP request, with the cookies it set.</returns>
    public async Task<(TResult Result, HttpContext HttpContext)> RunInRequestAsync<TResult>(
        Func<IServiceProvider, Task<TResult>> operation, ClaimsPrincipal? user = null, HttpContext? cookiesFrom = null)
    {
        await using var scope = _provider.CreateAsyncScope();
        var httpContext = StartRequest(scope.ServiceProvider, user, cookiesFrom);
        return (await operation(scope.ServiceProvider), httpContext);
    }

    /// <summary>Reads the cookies a request set on its response.</summary>
    /// <param name="httpContext">The request.</param>
    /// <returns>The cookies, with their attributes.</returns>
    public static IList<SetCookieHeaderValue> ResponseCookies(HttpContext httpContext) =>
        SetCookieHeaderValue.ParseList(httpContext.Response.Headers.SetCookie.OfType<string>().ToList());

    public ValueTask DisposeAsync() => _provider.DisposeAsync();

    private static HttpContext StartRequest(IServiceProvider services, ClaimsPrincipal? user, HttpContext? cookiesFrom)
    {
        var httpContext = new DefaultHttpContext { RequestServices = services, User = user ?? new ClaimsPrincipal() };
        if (cookiesFrom is not null)
        {
            httpContext.Request.Headers.Cookie = string.Join("; ", ResponseCookies(cookiesFrom)
                .Where(cookie => !StringSegment.IsNullOrEmpty(cookie.Value))
                .Select(cookie => $"{cookie.Name}={cookie.Value}"));
        }

        services.GetRequiredService<IHttpContextAccessor>().HttpContext = httpContext;
        return httpContext;
    }
}
