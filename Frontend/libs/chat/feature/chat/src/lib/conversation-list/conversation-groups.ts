import { ChatConversationSummary } from '#kb-agent/chat/data-access/chat';

/**
 * The periods the conversations are grouped by, from the most recent.
 */
export const CONVERSATION_PERIODS = [
  'Today',
  'LastWeek',
  'LastMonth',
  'Older',
] as const;
export type ConversationPeriod = (typeof CONVERSATION_PERIODS)[number];

/**
 * The conversations last updated in one period, in the order they are listed.
 */
export interface ConversationGroup {
  period: ConversationPeriod;
  conversations: readonly ChatConversationSummary[];
}

const DAYS_IN_LAST_WEEK = 7;
const DAYS_IN_LAST_MONTH = 30;

/**
 * Groups conversations by the period of their last update, in the local time zone, keeping their order; periods
 * without conversations are left out.
 *
 * @param conversations The conversations.
 * @param now The current time.
 * @returns The groups, from the most recent period.
 */
export function groupByPeriod(
  conversations: readonly ChatConversationSummary[],
  now: Date,
): readonly ConversationGroup[] {
  return CONVERSATION_PERIODS.map((period) => ({
    period,
    conversations: conversations.filter(
      (conversation) => periodOf(conversation.updatedAt, now) === period,
    ),
  })).filter((group) => group.conversations.length > 0);
}

function periodOf(updatedAt: string, now: Date): ConversationPeriod {
  const time = Date.parse(updatedAt);
  if (time >= startOfDay(now, 0)) {
    return 'Today';
  }
  if (time >= startOfDay(now, DAYS_IN_LAST_WEEK)) {
    return 'LastWeek';
  }
  if (time >= startOfDay(now, DAYS_IN_LAST_MONTH)) {
    return 'LastMonth';
  }
  return 'Older';
}

function startOfDay(now: Date, daysAgo: number): number {
  return new Date(
    now.getFullYear(),
    now.getMonth(),
    now.getDate() - daysAgo,
  ).getTime();
}
