using ArchUnitNET.Domain;
using ArchUnitNET.Domain.Extensions;
using ArchUnitNET.xUnitV3;
using Backend.Domain.Audit;
using Xunit;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Backend.Architecture.Tests;

public sealed class AuditMetadataTests
{
    private const string NullablePrefix = "System.Nullable`1";

    private static readonly HashSet<string> AllowedTypes =
    [
        typeof(Guid).FullName!, typeof(short).FullName!, typeof(int).FullName!, typeof(long).FullName!, typeof(decimal).FullName!,
    ];

    [Fact]
    public void Audit_metadata_holds_only_identifiers_enum_values_and_numbers() =>
        Classes().That().ImplementInterface(typeof(IAuditMetadata)).Should()
            .FollowCustomCondition(
                metadata => metadata.GetPropertyMembers()
                    .Where(property => property.Visibility == Visibility.Public && property.IsStatic != true)
                    .All(property => property.Getter is { } getter && IsAllowed(getter.ReturnTypeInstance)),
                "hold only Guid, enum and number properties",
                "holds a property of another type")
            .Check(BackendArchitecture.Instance);

    private static bool IsAllowed(ITypeInstance<IType> type) =>
        type.Type.FullName.StartsWith(NullablePrefix, StringComparison.Ordinal)
            ? type.GenericArguments.All(argument => IsAllowedValue(argument.Type))
            : IsAllowedValue(type.Type);

    private static bool IsAllowedValue(IType type) =>
        type is ArchUnitNET.Domain.Enum || AllowedTypes.Contains(type.FullName);
}
