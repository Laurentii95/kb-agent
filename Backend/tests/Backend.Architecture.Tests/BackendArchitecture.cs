using System.Reflection;
using ArchUnitNET.Loader;
using ArchUnitArchitecture = ArchUnitNET.Domain.Architecture;

namespace Backend.Architecture.Tests;

internal static class BackendArchitecture
{
    public static readonly Assembly Domain = Assembly.Load("Backend.Domain");
    public static readonly Assembly Application = Assembly.Load("Backend.Application");
    public static readonly Assembly Infrastructure = Assembly.Load("Backend.Infrastructure");
    public static readonly Assembly Api = Assembly.Load("Backend.Api");
    public static readonly Assembly Worker = Assembly.Load("Backend.Worker");
    public static readonly Assembly Agent = Assembly.Load("Backend.Agent");

    public static readonly ArchUnitArchitecture Instance =
        new ArchLoader().LoadAssemblies(Domain, Application, Infrastructure, Api, Worker, Agent).Build();
}
