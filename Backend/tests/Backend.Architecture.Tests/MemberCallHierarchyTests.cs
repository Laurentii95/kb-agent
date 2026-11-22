using ArchUnitNET.Domain;
using ArchUnitNET.Domain.Dependencies;
using Xunit;

namespace Backend.Architecture.Tests;

public sealed class MemberCallHierarchyTests
{
    private const int PrivateLevel = 1;
    private const int ProtectedLevel = 2;
    private const int InternalLevel = 3;
    private const int PublicLevel = 4;

    private static readonly HashSet<string> RecordSynthesizedMembers =
    [
        "Equals", "GetHashCode", "ToString", "PrintMembers", "Deconstruct", "op_Equality", "op_Inequality", "<Clone>$",
    ];

    [Fact]
    public void Methods_never_call_more_visible_or_wrapped_members_of_their_own_type()
    {
        var violations = BackendArchitecture.Instance.MethodMembers
            .Where(caller => !caller.IsCompilerGenerated && !IsRecordSynthesized(caller))
            .SelectMany(caller => caller.MemberDependencies
                .OfType<MethodCallDependency>()
                .Select(call => call.TargetMember)
                .OfType<MethodMember>()
                .Where(callee => callee.DeclaringType.Equals(caller.DeclaringType)
                    && !callee.IsCompilerGenerated
                    && callee.MethodForm != MethodForm.Constructor
                    && !callee.Equals(caller)
                    && Violates(LevelOf(caller), LevelOf(callee)))
                .Select(callee => $"{caller.FullName} calls {callee.FullName}"))
            .Distinct()
            .ToList();

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    private static bool IsRecordSynthesized(MethodMember member)
        => member.DeclaringType is Class { IsRecord: true }
            && RecordSynthesizedMembers.Contains(member.Name.Split('(')[0]);

    private static bool Violates(int callerLevel, int calleeLevel)
        => calleeLevel > callerLevel || (callerLevel >= ProtectedLevel && calleeLevel >= ProtectedLevel);

    private static int LevelOf(MethodMember member)
        => member.MethodForm == MethodForm.Constructor
            ? PublicLevel
            : member.Visibility switch
            {
                Visibility.Public => PublicLevel,
                Visibility.Internal or Visibility.ProtectedInternal => InternalLevel,
                Visibility.Protected or Visibility.PrivateProtected => ProtectedLevel,
                _ => PrivateLevel,
            };
}
