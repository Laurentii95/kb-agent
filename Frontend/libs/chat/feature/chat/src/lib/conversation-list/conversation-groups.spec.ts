import { ChatConversationSummary } from '#kb-agent/chat/data-access/chat';
import { groupByPeriod } from './conversation-groups';

const NOW = new Date(2026, 11, 10, 9, 30);

function updatedOn(id: string, updatedAt: Date): ChatConversationSummary {
  return {
    id,
    title: id,
    createdAt: updatedAt.toISOString(),
    updatedAt: updatedAt.toISOString(),
  };
}

describe('groupByPeriod', () => {
  it('groups the conversations by the period of their last update', () => {
    const conversations = [
      updatedOn('today', new Date(2026, 11, 10, 0, 0)),
      updatedOn('yesterday', new Date(2026, 11, 9, 23, 59)),
      updatedOn('week', new Date(2026, 11, 3, 0, 0)),
      updatedOn('month', new Date(2026, 11, 2, 23, 59)),
      updatedOn('month-start', new Date(2026, 10, 10, 0, 0)),
      updatedOn('older', new Date(2026, 10, 9, 23, 59)),
    ];

    const groups = groupByPeriod(conversations, NOW);

    expect(
      groups.map((group) => ({
        period: group.period,
        ids: group.conversations.map((conversation) => conversation.id),
      })),
    ).toEqual([
      { period: 'Today', ids: ['today'] },
      { period: 'LastWeek', ids: ['yesterday', 'week'] },
      { period: 'LastMonth', ids: ['month', 'month-start'] },
      { period: 'Older', ids: ['older'] },
    ]);
  });

  it('leaves out the periods without conversations', () => {
    const groups = groupByPeriod(
      [updatedOn('older', new Date(2025, 0, 1))],
      NOW,
    );

    expect(groups.map((group) => group.period)).toEqual(['Older']);
  });

  it('has no groups without conversations', () => {
    expect(groupByPeriod([], NOW)).toEqual([]);
  });
});
