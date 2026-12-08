import { computed, signal } from '@angular/core';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen, within } from '@testing-library/angular';
import { ChatModel, ChatModelsFacade } from '#kb-agent/chat/data-access/chat';
import { ModelSelectComponent } from './model-select.component';

const LABEL = { name: 'chat.model.label' };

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

function optionNames(group: HTMLElement): (string | undefined)[] {
  return within(group)
    .getAllByRole('option')
    .map((option) => option.textContent?.trim());
}

async function renderSelect(
  chatModelsFacade: ReturnType<typeof fakeChatModelsFacade>,
) {
  await render(ModelSelectComponent, {
    providers: [
      provideTranslateService(),
      { provide: ChatModelsFacade, useValue: chatModelsFacade },
    ],
  });
}

describe('ModelSelectComponent', () => {
  it('shows the model that answers the next question', async () => {
    await renderSelect(fakeChatModelsFacade([FAST, ADVANCED]));

    await vi.waitFor(() =>
      expect(screen.getByRole('combobox', LABEL).textContent).toContain(
        'Test Fast',
      ),
    );
  });

  it('lists the models grouped by category, from the fastest', async () => {
    await renderSelect(fakeChatModelsFacade([ADVANCED, FAST, OPENAI]));

    fireEvent.click(screen.getByRole('combobox', LABEL));

    const fast = await screen.findByRole('group', {
      name: 'chat.model.categories.Fast',
    });
    const advanced = screen.getByRole('group', {
      name: 'chat.model.categories.Advanced',
    });
    expect(
      screen.queryByRole('group', { name: 'chat.model.categories.Balanced' }),
    ).toBeNull();
    expect(optionNames(fast)).toEqual(['Test Fast', 'Test OpenAI']);
    expect(optionNames(advanced)).toEqual(['Test Advanced']);
  });

  it('chooses the model the user selects', async () => {
    const chatModelsFacade = fakeChatModelsFacade([FAST, ADVANCED]);
    await renderSelect(chatModelsFacade);

    fireEvent.click(screen.getByRole('combobox', LABEL));
    fireEvent.click(
      await screen.findByRole('option', { name: 'Test Advanced' }),
    );

    expect(chatModelsFacade.select).toHaveBeenCalledWith(ADVANCED.id);
  });

  it('is hidden when the user can use no model', async () => {
    await renderSelect(fakeChatModelsFacade([]));

    expect(screen.queryByRole('combobox', LABEL)).toBeNull();
  });
});
