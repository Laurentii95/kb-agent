using ArchUnitNET.Domain.Dependencies;
using ArchUnitNET.xUnitV3;
using Xunit;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Backend.Architecture.Tests;

// BannedApiAnalyzers 4.14.0 and later do not report indexer access, so IConfiguration["..."] is checked here.
public sealed class ConfigurationAccessTests
{
    private const string ConfigurationNamespace = "Microsoft.Extensions.Configuration.";
    private const string IndexerGetter = "get_Item(";

    [Fact]
    public void Configuration_is_never_read_by_key() =>
        Types().Should()
            .FollowCustomCondition(
                type => !type.Members
                    .SelectMany(member => member.MemberDependencies)
                    .OfType<MethodCallDependency>()
                    .Any(call => call.Target.FullName.StartsWith(ConfigurationNamespace, StringComparison.Ordinal)
                        && call.TargetMember.Name.StartsWith(IndexerGetter, StringComparison.Ordinal)),
                "not read configuration by key (use an options class, backend.md, Configuration)",
                "reads configuration by key")
            .Check(BackendArchitecture.Instance);
}
