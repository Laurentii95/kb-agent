import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import { SessionFacade } from '#kb-agent/auth/data-access/account';
import { ApiProblemError } from '#kb-agent/shared/data-access/http';
import { CreateTenantFormComponent } from './create-tenant-form.component';

const SUBMIT = { name: 'auth.account.createTenant.submit' };

function typeName(value: string): void {
  fireEvent.input(screen.getByLabelText('auth.account.fields.workspaceName'), {
    target: { value },
  });
}

async function renderForm(createTenant: () => Promise<void>) {
  const sessionFacade = { createTenant: vi.fn(createTenant) };
  const created = vi.fn();
  const failed = vi.fn();
  await render(CreateTenantFormComponent, {
    providers: [
      provideTranslateService(),
      { provide: SessionFacade, useValue: sessionFacade },
    ],
    on: { created, failed },
  });
  return { sessionFacade, created, failed };
}

describe('CreateTenantFormComponent', () => {
  it('creates the workspace with the trimmed name and tells it was created', async () => {
    const { sessionFacade, created } = await renderForm(() =>
      Promise.resolve(),
    );

    typeName(' Bianchi Studio ');
    fireEvent.click(screen.getByRole('button', SUBMIT));

    await vi.waitFor(() => expect(created).toHaveBeenCalledOnce());
    expect(sessionFacade.createTenant).toHaveBeenCalledWith({
      name: 'Bianchi Studio',
    });
  });

  it('does not create a workspace with a blank name', async () => {
    const { sessionFacade } = await renderForm(() => Promise.resolve());

    typeName('   ');
    fireEvent.click(screen.getByRole('button', SUBMIT));

    expect(
      await screen.findByText('auth.account.validation.workspaceNameRequired'),
    ).toBeTruthy();
    expect(sessionFacade.createTenant).not.toHaveBeenCalled();
  });

  it('shows the error the backend answers with under the name and tells it failed', async () => {
    const { created, failed } = await renderForm(() =>
      Promise.reject(
        new ApiProblemError({
          status: 400,
          title: 'The request is not valid.',
          detail: 'One or more fields are not valid.',
          code: 'common.validation_failed',
          errors: {
            name: ['Enter a workspace name of at most 200 characters.'],
          },
        }),
      ),
    );

    typeName('Bianchi Studio');
    fireEvent.click(screen.getByRole('button', SUBMIT));

    expect(
      await screen.findByText(
        'Enter a workspace name of at most 200 characters.',
      ),
    ).toBeTruthy();
    expect(failed).toHaveBeenCalledOnce();
    expect(created).not.toHaveBeenCalled();
  });
});
