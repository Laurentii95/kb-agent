using System.Text.Json.Serialization;
using Backend.Application.Common.Abstractions;
using Microsoft.AspNetCore.SignalR.StackExchangeRedis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Backend.Infrastructure.RealTime;

/// <summary>Registration of the real-time messages.</summary>
public static class RealTimeExtensions
{
    private const string ChannelPrefix = "kb-agent";

    /// <summary>
    /// Registers SignalR with enums as strings and the Valkey backplane, so a message sent by any process reaches the
    /// clients connected to any API replica, and the notifier of the document status changes; options are validated
    /// at startup.
    /// </summary>
    /// <param name="services">The application services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddRealTime(this IServiceCollection services)
    {
        services.AddOptions<BackplaneOptions>()
            .BindConfiguration(BackplaneOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSignalR()
            .AddJsonProtocol(options =>
                options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)))
            .AddStackExchangeRedis();
        services.AddOptions<RedisOptions>()
            .Configure<IOptions<BackplaneOptions>>((redis, backplane) =>
            {
                redis.Configuration = ConfigurationOptions.Parse(backplane.Value.Valkey);
                redis.Configuration.ChannelPrefix = RedisChannel.Literal(ChannelPrefix);
            });
        services.AddSingleton<IDocumentStatusNotifier, SignalRDocumentStatusNotifier>();
        return services;
    }
}
