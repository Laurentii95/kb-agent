import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { computed, signal } from '@angular/core';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen, within } from '@testing-library/angular';
import { ChatModel, ChatModelsFacade } from '#kb-agent/chat/data-access/chat';
import { ModelSelectComponent } from './model-select.component';

const CURRENT = { name: 'chat.model.current' };

const FAST: ChatModel = {
  id: 'test-fast',
  provider: 'Anthropic',
  displayName: 'Test Fast',
  category: 'Fast',
  isDefault: true,
};
const ADVANCED: ChatModel = {
  id: 'test-advanced',
  provider: 'Anthropic',
  displayName: 'Test Advanced',
  category: 'Advanced',
  isDefault: false,
};
const OPENAI: ChatModel = {
  id: 'test-openai',
  provider: 'OpenAI',
  displayName: 'Test OpenAI',
  category: 'Fast',
  isDefault: false,
};

function fakeChatModelsFacade(models: readonly ChatModel[]) {
  const modelId = signal<string | null>(null);
  return {
    models: signal(models).asReadonly(),
    modelId: computed(
      () => modelId() ?? models.find((model) => model.isDefault)?.id ?? null,
    ),
    select: vi.fn((id: string | null) => modelId.set(id)),
  };
}

function itemsIn(group: HTMLElement, names: readonly string[]): HTMLElement[] {
  return names.map((name) =>
    within(group).getByRole('menuitemradio', { name }),
  );
}

async function renderSelect(
  chatModelsFacade: ReturnType<typeof fakeChatModelsFacade>,
) {
  await render(ModelSelectComponent, {
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideTranslateService(),
      { provide: ChatModelsFacade, useValue: chatModelsFacade },
    ],
  });
}

describe('ModelSelectComponent', () => {
  it('shows the model that answers the next question', async () => {
    await renderSelect(fakeChatModelsFacade([FAST, ADVANCED]));

    expect(screen.getByRole('button', CURRENT).textContent).toContain(
      'Test Fast',
    );
  });

  it('shows the logo of the provider of the model', async () => {
    const chatModelsFacade = fakeChatModelsFacade([FAST, OPENAI]);
    chatModelsFacade.select(OPENAI.id);
    await renderSelect(chatModelsFacade);

    const logo = screen
      .getByRole('button', CURRENT)
      .querySelector('[data-mat-icon-namespace="llm-provider"]');
    expect(logo?.getAttribute('data-mat-icon-name')).toBe('OpenAI');
  });

  it('lists the models grouped by category, from the fastest', async () => {
    await renderSelect(fakeChatModelsFacade([ADVANCED, FAST, OPENAI]));

    fireEvent.click(screen.getByRole('button', CURRENT));

    const fast = await screen.findByRole('group', {
      name: 'chat.model.categories.Fast',
    });
    const advanced = screen.getByRole('group', {
      name: 'chat.model.categories.Advanced',
    });
    expect(
      screen.queryByRole('group', { name: 'chat.model.categories.Balanced' }),
    ).toBeNull();
    expect(within(fast).getAllByRole('menuitemradio')).toEqual(
      itemsIn(fast, ['Test Fast', 'Test OpenAI']),
    );
    expect(within(advanced).getAllByRole('menuitemradio')).toEqual(
      itemsIn(advanced, ['Test Advanced']),
    );
  });

  it('marks the model that answers the next question', async () => {
    await renderSelect(fakeChatModelsFacade([FAST, ADVANCED]));

    fireEvent.click(screen.getByRole('button', CURRENT));

    expect(
      (
        await screen.findByRole('menuitemradio', { name: 'Test Fast' })
      ).getAttribute('aria-checked'),
    ).toBe('true');
    expect(
      screen
        .getByRole('menuitemradio', { name: 'Test Advanced' })
        .getAttribute('aria-checked'),
    ).toBe('false');
  });

  it('chooses the model the user selects', async () => {
    const chatModelsFacade = fakeChatModelsFacade([FAST, ADVANCED]);
    await renderSelect(chatModelsFacade);

    fireEvent.click(screen.getByRole('button', CURRENT));
    fireEvent.click(
      await screen.findByRole('menuitemradio', { name: 'Test Advanced' }),
    );

    expect(chatModelsFacade.select).toHaveBeenCalledWith(ADVANCED.id);
  });

  it('is hidden when the user can use no model', async () => {
    await renderSelect(fakeChatModelsFacade([]));

    expect(screen.queryByRole('button', CURRENT)).toBeNull();
  });
});
