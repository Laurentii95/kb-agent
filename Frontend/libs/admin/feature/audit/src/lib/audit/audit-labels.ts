import {
  AuditAction,
  AuditActorType,
  AuditEntityType,
} from '#kb-agent/admin/data-access/audit';

export const ACTION_LABELS: Readonly<Record<AuditAction, string>> = {
  TenantCreated: 'admin.audit.actionNames.TenantCreated',
  MembershipCreated: 'admin.audit.actionNames.MembershipCreated',
  AccountLockedOut: 'admin.audit.actionNames.AccountLockedOut',
  PasswordReset: 'admin.audit.actionNames.PasswordReset',
  TwoFactorEnabled: 'admin.audit.actionNames.TwoFactorEnabled',
  TwoFactorDisabled: 'admin.audit.actionNames.TwoFactorDisabled',
  RecoveryCodesRenewed: 'admin.audit.actionNames.RecoveryCodesRenewed',
  CollectionCreated: 'admin.audit.actionNames.CollectionCreated',
  CollectionUpdated: 'admin.audit.actionNames.CollectionUpdated',
  CollectionDeleted: 'admin.audit.actionNames.CollectionDeleted',
  GrantCreated: 'admin.audit.actionNames.GrantCreated',
  DocumentUploaded: 'admin.audit.actionNames.DocumentUploaded',
  DocumentRenamed: 'admin.audit.actionNames.DocumentRenamed',
  DocumentDeleted: 'admin.audit.actionNames.DocumentDeleted',
  LlmProviderKeySet: 'admin.audit.actionNames.LlmProviderKeySet',
  LlmProviderKeyRemoved: 'admin.audit.actionNames.LlmProviderKeyRemoved',
  DefaultLlmModelChanged: 'admin.audit.actionNames.DefaultLlmModelChanged',
  EnabledLlmModelsChanged: 'admin.audit.actionNames.EnabledLlmModelsChanged',
  UsageLimitChanged: 'admin.audit.actionNames.UsageLimitChanged',
  InvitationCreated: 'admin.audit.actionNames.InvitationCreated',
  InvitationRevoked: 'admin.audit.actionNames.InvitationRevoked',
  InvitationAccepted: 'admin.audit.actionNames.InvitationAccepted',
  MembershipRoleChanged: 'admin.audit.actionNames.MembershipRoleChanged',
  MembershipRemoved: 'admin.audit.actionNames.MembershipRemoved',
  OwnershipTransferred: 'admin.audit.actionNames.OwnershipTransferred',
  MemberLlmAccessChanged: 'admin.audit.actionNames.MemberLlmAccessChanged',
  MemberUsageLimitChanged: 'admin.audit.actionNames.MemberUsageLimitChanged',
};

export const ENTITY_LABELS: Readonly<Record<AuditEntityType, string>> = {
  Tenant: 'admin.audit.entityNames.Tenant',
  Membership: 'admin.audit.entityNames.Membership',
  User: 'admin.audit.entityNames.User',
  Collection: 'admin.audit.entityNames.Collection',
  CollectionGrant: 'admin.audit.entityNames.CollectionGrant',
  Document: 'admin.audit.entityNames.Document',
  LlmProviderKey: 'admin.audit.entityNames.LlmProviderKey',
  Invitation: 'admin.audit.entityNames.Invitation',
};

export const ACTOR_LABELS: Readonly<Record<AuditActorType, string>> = {
  User: 'admin.audit.actorNames.DeletedUser',
  Integration: 'admin.audit.actorNames.Integration',
  ExternalPrincipal: 'admin.audit.actorNames.ExternalPrincipal',
  System: 'admin.audit.actorNames.System',
};
