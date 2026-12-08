import { TestBed } from '@angular/core/testing';
import { provideTranslateService, TranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { InvitationAcceptanceFacade } from './invitation-acceptance.facade';
import { InvitationsApiService } from './invitations-api.service';

const LINK = {
  tenantId: '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3d',
  invitationId: '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3e',
  token: 'secret',
};

function createFacade() {
  const api = {
    inspectInvitation: vi.fn(() => Promise.resolve()),
    acceptInvitation: vi.fn(() => Promise.resolve()),
  };
  TestBed.configureTestingModule({
    providers: [
      provideTranslateService(),
      { provide: InvitationsApiService, useValue: api },
    ],
  });
  return { facade: TestBed.inject(InvitationAcceptanceFacade), api };
}

describe('InvitationAcceptanceFacade', () => {
  it('reads the invitation with the values of the link', async () => {
    const { facade, api } = createFacade();

    await facade.inspect(LINK);

    expect(api.inspectInvitation).toHaveBeenCalledWith(LINK.invitationId, {
      tenantId: LINK.tenantId,
      token: LINK.token,
    });
  });

  it('accepts the invitation in the current language of the UI', async () => {
    const { facade, api } = createFacade();
    await firstValueFrom(TestBed.inject(TranslateService).use('de'));

    await facade.accept(LINK, 'Correct-horse-42');

    expect(api.acceptInvitation).toHaveBeenCalledWith(LINK.invitationId, {
      tenantId: LINK.tenantId,
      token: LINK.token,
      password: 'Correct-horse-42',
      language: 'De',
    });
  });
});
