import { TestBed } from '@angular/core/testing';
import { AccountApiService } from './account-api.service';
import { UserTenant, UserTenantsFacade } from './user-tenants.facade';

const TENANTS: UserTenant[] = [
  {
    tenantId: '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3e',
    name: 'Bianchi Studio',
    role: 'Member',
  },
  {
    tenantId: '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3f',
    name: 'Rossi Consulting',
    role: 'Owner',
  },
];

describe('UserTenantsFacade', () => {
  let searchUserTenants: AccountApiService['searchUserTenants'];
  let facade: UserTenantsFacade;

  beforeEach(() => {
    searchUserTenants = vi.fn(() =>
      Promise.resolve({ items: TENANTS, totalCount: 2, offset: 0, limit: 200 }),
    );
    TestBed.configureTestingModule({
      providers: [
        { provide: AccountApiService, useValue: { searchUserTenants } },
      ],
    });
    facade = TestBed.inject(UserTenantsFacade);
  });

  it('has no workspaces before loading', () => {
    expect(facade.tenants()).toEqual([]);
  });

  it('loads the workspaces of the user by name, up to the largest page', async () => {
    await facade.load();

    expect(searchUserTenants).toHaveBeenCalledWith(
      { search: null },
      { offset: 0, limit: 200, sort: 'NameAsc' },
    );
    expect(facade.tenants()).toEqual(TENANTS);
  });
});
