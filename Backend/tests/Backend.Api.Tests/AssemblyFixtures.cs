using Backend.Testing;
using Xunit;

[assembly: AssemblyFixture(typeof(PostgresFixture))]
[assembly: AssemblyFixture(typeof(SeaweedFsFixture))]
[assembly: AssemblyFixture(typeof(ValkeyFixture))]
