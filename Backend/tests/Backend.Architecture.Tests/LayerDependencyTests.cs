using System.Text.RegularExpressions;
using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.xUnitV3;
using Xunit;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Backend.Architecture.Tests;

public sealed partial class LayerDependencyTests
{
    private static readonly IObjectProvider<IType> Domain =
        Types().That().ResideInAssembly(BackendArchitecture.Domain).As("Domain");

    private static readonly IObjectProvider<IType> Application =
        Types().That().ResideInAssembly(BackendArchitecture.Application).As("Application");

    private static readonly IObjectProvider<IType> Infrastructure =
        Types().That().ResideInAssembly(BackendArchitecture.Infrastructure).As("Infrastructure");

    private static readonly IObjectProvider<IType> Api =
        Types().That().ResideInAssembly(BackendArchitecture.Api).As("Api");

    private static readonly IObjectProvider<IType> Worker =
        Types().That().ResideInAssembly(BackendArchitecture.Worker).As("Worker");

    private static readonly IObjectProvider<IType> Agent =
        Types().That().ResideInAssembly(BackendArchitecture.Agent).As("Agent");

    [Fact]
    public void Domain_does_not_depend_on_other_layers() =>
        Types().That().Are(Domain).Should()
            .NotDependOnAny(Application).AndShould().NotDependOnAny(Infrastructure).AndShould().NotDependOnAny(Api)
            .AndShould().NotDependOnAny(Worker).AndShould().NotDependOnAny(Agent)
            .WithoutRequiringPositiveResults()
            .Check(BackendArchitecture.Instance);

    [Fact]
    public void Application_does_not_depend_on_infrastructure_or_hosts() =>
        Types().That().Are(Application).Should()
            .NotDependOnAny(Infrastructure).AndShould().NotDependOnAny(Api).AndShould().NotDependOnAny(Worker)
            .AndShould().NotDependOnAny(Agent)
            .WithoutRequiringPositiveResults()
            .Check(BackendArchitecture.Instance);

    [Fact]
    public void Infrastructure_does_not_depend_on_hosts_or_the_agent() =>
        Types().That().Are(Infrastructure).Should().NotDependOnAny(Api).AndShould().NotDependOnAny(Worker)
            .AndShould().NotDependOnAny(Agent)
            .WithoutRequiringPositiveResults()
            .Check(BackendArchitecture.Instance);

    [Fact]
    public void Agent_does_not_depend_on_infrastructure_or_hosts() =>
        Types().That().Are(Agent).Should()
            .NotDependOnAny(Infrastructure).AndShould().NotDependOnAny(Api).AndShould().NotDependOnAny(Worker)
            .WithoutRequiringPositiveResults()
            .Check(BackendArchitecture.Instance);

    [Fact]
    public void Api_does_not_depend_on_worker() =>
        Types().That().Are(Api).Should().NotDependOnAny(Worker)
            .WithoutRequiringPositiveResults()
            .Check(BackendArchitecture.Instance);

    [Fact]
    public void Worker_does_not_depend_on_api() =>
        Types().That().Are(Worker).Should().NotDependOnAny(Api)
            .WithoutRequiringPositiveResults()
            .Check(BackendArchitecture.Instance);

    [Fact]
    public void Application_does_not_use_aspnetcore_or_npgsql() =>
        Types().That().Are(Application).Should()
            .FollowCustomCondition(
                type => !type.Dependencies.Any(dependency => ForbiddenInApplication().IsMatch(dependency.Target.Namespace.FullName)),
                "not use ASP.NET Core or the Npgsql provider",
                "uses ASP.NET Core or the Npgsql provider")
            .WithoutRequiringPositiveResults()
            .Check(BackendArchitecture.Instance);

    [GeneratedRegex(@"^(Microsoft\.AspNetCore|Npgsql)(\.|$)")]
    private static partial Regex ForbiddenInApplication();
}
