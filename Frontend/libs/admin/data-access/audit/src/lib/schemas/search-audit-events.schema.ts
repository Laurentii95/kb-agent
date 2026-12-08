import * as z from 'zod';
import { pagedResponse } from '#kb-agent/shared/data-access/http';

export const AUDIT_ACTIONS = [
  'TenantCreated',
  'MembershipCreated',
  'AccountLockedOut',
  'PasswordReset',
  'TwoFactorEnabled',
  'TwoFactorDisabled',
  'RecoveryCodesRenewed',
  'CollectionCreated',
  'CollectionUpdated',
  'CollectionDeleted',
  'GrantCreated',
  'DocumentUploaded',
  'DocumentRenamed',
  'DocumentDeleted',
  'LlmProviderKeySet',
  'LlmProviderKeyRemoved',
  'DefaultLlmModelChanged',
  'EnabledLlmModelsChanged',
  'UsageLimitChanged',
  'InvitationCreated',
  'InvitationRevoked',
  'InvitationAccepted',
  'MembershipRoleChanged',
  'MembershipRemoved',
  'OwnershipTransferred',
  'MemberLlmAccessChanged',
  'MemberUsageLimitChanged',
] as const;
export type AuditAction = (typeof AUDIT_ACTIONS)[number];

export const AUDIT_ACTOR_TYPES = [
  'User',
  'Integration',
  'ExternalPrincipal',
  'System',
] as const;
export type AuditActorType = (typeof AUDIT_ACTOR_TYPES)[number];

export const AUDIT_ENTITY_TYPES = [
  'Tenant',
  'Membership',
  'User',
  'Collection',
  'CollectionGrant',
  'Document',
  'LlmProviderKey',
  'Invitation',
] as const;
export type AuditEntityType = (typeof AUDIT_ENTITY_TYPES)[number];

export const AUDIT_EVENT_SORTS = ['OccurredAtDesc', 'OccurredAtAsc'] as const;
export type AuditEventSort = (typeof AUDIT_EVENT_SORTS)[number];

export const SEARCH_AUDIT_EVENTS_REQUEST = z.object({
  action: z.array(z.enum(AUDIT_ACTIONS)).nullable(),
  occurredFrom: z.iso.datetime({ offset: true }).nullable(),
  occurredTo: z.iso.datetime({ offset: true }).nullable(),
  search: z.string().nullable(),
});

export type SearchAuditEventsRequest = z.infer<
  typeof SEARCH_AUDIT_EVENTS_REQUEST
>;

export const AUDIT_EVENT_RESPONSE = z.object({
  id: z.uuid(),
  actorType: z.enum(AUDIT_ACTOR_TYPES),
  actorEmail: z.string().nullable(),
  action: z.enum(AUDIT_ACTIONS),
  entityType: z.enum(AUDIT_ENTITY_TYPES),
  entityId: z.uuid(),
  occurredAt: z.iso.datetime({ offset: true }),
});

export type AuditEventResponse = z.infer<typeof AUDIT_EVENT_RESPONSE>;

export const SEARCH_AUDIT_EVENTS_RESPONSE = pagedResponse(AUDIT_EVENT_RESPONSE);

export type SearchAuditEventsResponse = z.infer<
  typeof SEARCH_AUDIT_EVENTS_RESPONSE
>;
