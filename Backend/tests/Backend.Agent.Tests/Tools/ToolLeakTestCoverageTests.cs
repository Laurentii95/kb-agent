using AwesomeAssertions;
using Backend.Agent.Tools;
using Backend.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Backend.Agent.Tests.Tools;

public sealed class ToolLeakTestCoverageTests
{
    [Fact]
    public void Every_registered_tool_has_its_leak_tests()
    {
        var tools = new ServiceCollection().AddAgent()
            .Where(service => service.ServiceType == typeof(IAgentTool))
            .Select(service => service.ImplementationType)
            .ToList();
        var testedTools = typeof(ToolLeakTestCoverageTests).Assembly.GetTypes()
            .Where(type => type is { IsAbstract: false, BaseType.IsGenericType: true }
                && type.BaseType.GetGenericTypeDefinition() == typeof(ToolLeakTests<>))
            .Select(type => type.BaseType?.GetGenericArguments()[0])
            .ToList();

        tools.Should().NotBeEmpty().And.BeSubsetOf(testedTools);
    }
}
