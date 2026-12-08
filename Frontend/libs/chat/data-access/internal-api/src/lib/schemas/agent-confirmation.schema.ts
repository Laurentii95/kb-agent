import * as z from 'zod';
import { CHAT_CONFIRMATION_REASONS } from '#kb-agent/chat/data-access/chat';

export const AGENT_CONFIRMATION_RESPONSE = z.object({
  agentRequestId: z.uuid(),
  reason: z.enum(CHAT_CONFIRMATION_REASONS),
  spentCostUsd: z.number(),
  estimatedCostUsd: z.number(),
});
