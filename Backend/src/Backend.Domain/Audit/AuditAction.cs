namespace Backend.Domain.Audit;

/// <summary>The actions recorded in the audit trail.</summary>
public enum AuditAction : short
{
    TenantCreated = 1,
    MembershipCreated = 2,
    AccountLockedOut = 3,
    PasswordReset = 4,
    TwoFactorEnabled = 5,
    TwoFactorDisabled = 6,
    RecoveryCodesRenewed = 7,
    CollectionCreated = 8,
    CollectionUpdated = 9,
    CollectionDeleted = 10,
    GrantCreated = 11,
    DocumentUploaded = 12,
    DocumentRenamed = 13,
    DocumentDeleted = 14,
    LlmProviderKeySet = 15,
    LlmProviderKeyRemoved = 16,
    DefaultLlmModelChanged = 17,
    EnabledLlmModelsChanged = 18,
    UsageLimitChanged = 19,
    InvitationCreated = 20,
    InvitationRevoked = 21,
    InvitationAccepted = 22,
    MembershipRoleChanged = 23,
    MembershipRemoved = 24,
    OwnershipTransferred = 25,
    MemberLlmAccessChanged = 26,
    MemberUsageLimitChanged = 27,
}
