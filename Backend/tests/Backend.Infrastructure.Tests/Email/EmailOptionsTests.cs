using AwesomeAssertions;
using Backend.Infrastructure.Email;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Options;
using Xunit;

namespace Backend.Infrastructure.Tests.Email;

public sealed class EmailOptionsTests
{
    private const string OverrideRecipientKey = "Email:OverrideRecipient";

    private const string UsernameKey = "Email:Username";

    private const string OverrideAddress = "staging@kb-agent.test";

    [Fact]
    public void Accepts_a_complete_configuration_in_development()
    {
        var options = ResolveOptions(Environments.Development, []);

        options.Should().BeEquivalentTo(new { Host = "smtp.kb-agent.test", Port = 1025, OverrideRecipient = (string?)null });
    }

    [Fact]
    public void Fails_when_the_recipient_override_is_set_in_production()
    {
        var resolve = () => ResolveOptions(Environments.Production, new() { [OverrideRecipientKey] = OverrideAddress });

        resolve.Should().Throw<OptionsValidationException>().WithMessage("*OverrideRecipient is forbidden in Production*");
    }

    [Fact]
    public void Fails_when_the_recipient_override_is_missing_in_staging()
    {
        var resolve = () => ResolveOptions(Environments.Staging, []);

        resolve.Should().Throw<OptionsValidationException>().WithMessage("*OverrideRecipient is required in Staging*");
    }

    [Fact]
    public void Accepts_the_recipient_override_in_staging()
    {
        var options = ResolveOptions(Environments.Staging, new() { [OverrideRecipientKey] = OverrideAddress });

        options.OverrideRecipient.Should().Be(OverrideAddress);
    }

    [Fact]
    public void Fails_when_the_username_is_set_without_the_password()
    {
        var resolve = () => ResolveOptions(Environments.Development, new() { [UsernameKey] = "smtp-user" });

        resolve.Should().Throw<OptionsValidationException>().WithMessage("*username and the password are set together*");
    }

    private static EmailOptions ResolveOptions(string environment, Dictionary<string, string?> overrides)
    {
        Dictionary<string, string?> settings = new()
        {
            ["Email:Host"] = "smtp.kb-agent.test",
            ["Email:Port"] = "1025",
            ["Email:FromAddress"] = "noreply@kb-agent.test",
            ["Email:FromName"] = "kb-agent",
        };
        foreach (var (key, value) in overrides)
        {
            settings[key] = value;
        }

        var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(settings).Build())
            .AddSingleton<IHostEnvironment>(new HostingEnvironment { EnvironmentName = environment })
            .AddEmail()
            .BuildServiceProvider();
        return services.GetRequiredService<IOptions<EmailOptions>>().Value;
    }
}
