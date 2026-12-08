import { ActivatedRoute, provideRouter, Router } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import {
  InvitationAcceptanceFacade,
  InvitationPreview,
} from '#kb-agent/auth/data-access/account';
import { ApiProblemError } from '#kb-agent/shared/data-access/http';
import { AcceptInvitationComponent } from './accept-invitation.component';

const TENANT_ID = '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3d';
const INVITATION_ID = '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3e';
const VALID_FRAGMENT = `tenantId=${TENANT_ID}&invitationId=${INVITATION_ID}&token=secret`;
const LINK = {
  tenantId: TENANT_ID,
  invitationId: INVITATION_ID,
  token: 'secret',
};
const PASSWORD = 'Brand-new-password-9';
const JOIN = { name: 'auth.account.acceptInvitation.join' };
const CREATE = { name: 'auth.account.acceptInvitation.createAndJoin' };

const NEW_USER: InvitationPreview = {
  tenantName: 'Rossi Consulting',
  email: 'ada@example.com',
  role: 'Member',
  expiresAt: '2026-12-15T10:00:00+00:00',
  accountExists: false,
};

const EXISTING_USER: InvitationPreview = { ...NEW_USER, accountExists: true };

const LINK_INVALID = new ApiProblemError({
  status: 422,
  title: 'Error',
  detail: 'The invitation link is not valid.',
  code: 'invitations.link_invalid',
});

async function renderPage(
  fragment: string | null,
  inspect: () => Promise<InvitationPreview>,
  accept: () => Promise<void> = () => Promise.resolve(),
) {
  const facade = { inspect: vi.fn(inspect), accept: vi.fn(accept) };
  await render(AcceptInvitationComponent, {
    providers: [
      provideRouter([]),
      provideTranslateService(),
      { provide: ActivatedRoute, useValue: { snapshot: { fragment } } },
      { provide: InvitationAcceptanceFacade, useValue: facade },
    ],
    configureTestBed: (testBed) => {
      vi.spyOn(testBed.inject(Router), 'navigate').mockResolvedValue(true);
    },
  });
  return facade;
}

function choose(password: string, repeated: string): void {
  fireEvent.input(screen.getByLabelText('auth.account.fields.password'), {
    target: { value: password },
  });
  fireEvent.input(
    screen.getByLabelText('auth.account.fields.confirmPassword'),
    { target: { value: repeated } },
  );
  fireEvent.click(screen.getByRole('button', CREATE));
}

describe('AcceptInvitationComponent', () => {
  it('reads the invitation of the link', async () => {
    const facade = await renderPage(VALID_FRAGMENT, () =>
      Promise.resolve(EXISTING_USER),
    );

    expect(
      await screen.findByText('auth.account.acceptInvitation.message'),
    ).toBeTruthy();
    expect(facade.inspect).toHaveBeenCalledWith(LINK);
  });

  it('joins with the existing account without asking a password', async () => {
    const facade = await renderPage(VALID_FRAGMENT, () =>
      Promise.resolve(EXISTING_USER),
    );

    fireEvent.click(await screen.findByRole('button', JOIN));

    expect((await screen.findByRole('status')).textContent).toContain(
      'auth.account.acceptInvitation.joined',
    );
    expect(facade.accept).toHaveBeenCalledWith(LINK, null);
    expect(screen.queryByLabelText('auth.account.fields.password')).toBeNull();
  });

  it('creates the account with the chosen password and joins', async () => {
    const facade = await renderPage(VALID_FRAGMENT, () =>
      Promise.resolve(NEW_USER),
    );
    await screen.findByRole('button', CREATE);

    choose(PASSWORD, PASSWORD);

    expect((await screen.findByRole('status')).textContent).toContain(
      'auth.account.acceptInvitation.joined',
    );
    expect(facade.accept).toHaveBeenCalledWith(LINK, PASSWORD);
  });

  it('shows that the passwords differ without accepting', async () => {
    const facade = await renderPage(VALID_FRAGMENT, () =>
      Promise.resolve(NEW_USER),
    );
    await screen.findByRole('button', CREATE);

    choose(PASSWORD, 'Another-password-9');

    expect(
      await screen.findByText('auth.account.validation.passwordsDiffer'),
    ).toBeTruthy();
    expect(facade.accept).not.toHaveBeenCalled();
  });

  it('says the link is not valid when the backend refuses it', async () => {
    await renderPage(VALID_FRAGMENT, () => Promise.reject(LINK_INVALID));

    expect(
      await screen.findByText('auth.account.acceptInvitation.invalid'),
    ).toBeTruthy();
  });

  it('says the link is not valid when it is refused on acceptance', async () => {
    await renderPage(
      VALID_FRAGMENT,
      () => Promise.resolve(EXISTING_USER),
      () => Promise.reject(LINK_INVALID),
    );

    fireEvent.click(await screen.findByRole('button', JOIN));

    expect(
      await screen.findByText('auth.account.acceptInvitation.invalid'),
    ).toBeTruthy();
  });

  it('says the link is not valid at once when it is missing', async () => {
    const facade = await renderPage(null, () => Promise.resolve(NEW_USER));

    expect(
      await screen.findByText('auth.account.acceptInvitation.invalid'),
    ).toBeTruthy();
    expect(facade.inspect).not.toHaveBeenCalled();
  });
});
