import { DatePipe } from '@angular/common';
import { Component, OnInit } from '@angular/core';
import { MatIconButton } from '@angular/material/button';
import { MatCard, MatCardContent } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import {
  MatFormField,
  MatLabel,
  MatPrefix,
} from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { MatOption, MatSelect } from '@angular/material/select';
import { MatSort, MatSortHeader, Sort } from '@angular/material/sort';
import {
  MatCell,
  MatCellDef,
  MatColumnDef,
  MatHeaderCell,
  MatHeaderCellDef,
  MatHeaderRow,
  MatHeaderRowDef,
  MatRow,
  MatRowDef,
  MatTable,
} from '@angular/material/table';
import { MatTooltip } from '@angular/material/tooltip';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import {
  Member,
  MembersFacade,
  MembersQuery,
  MemberSort,
  TENANT_ROLES,
  TenantRole,
} from '#kb-agent/admin/data-access/members';
import { ROLE_LABELS, RoleBadgeComponent } from '#kb-agent/admin/ui/roles';
import { PreferencesFacade } from '#kb-agent/shared/data-access/preferences';
import { PageHeaderComponent } from '#kb-agent/shared/ui/page-header';
import { ChangeRoleDialogComponent } from '../change-role-dialog/change-role-dialog.component';
import { MemberLlmAccessDialogComponent } from '../member-llm-access-dialog/member-llm-access-dialog.component';
import { RemoveMemberDialogComponent } from '../remove-member-dialog/remove-member-dialog.component';
import { TransferOwnershipDialogComponent } from '../transfer-ownership-dialog/transfer-ownership-dialog.component';

const PAGE_SIZES = [10, 20, 50] as const;
const EMAIL_COLUMN = 'email';
const JOINED_COLUMN = 'joined';
const DESCENDING = 'desc';

const EMAIL_SORTS: readonly [MemberSort, MemberSort] = [
  'EmailAsc',
  'EmailDesc',
];
const JOINED_SORTS: readonly [MemberSort, MemberSort] = [
  'JoinedAtAsc',
  'JoinedAtDesc',
];

/**
 * The members page: the members of the tenant, searched by address, filtered by role, sorted and paged, with their
 * role and the date they joined; the actions the user may take on a member open a dialog: change its role, set the
 * models it can use and its usage limit, transfer the ownership to it, or remove it after a confirmation.
 */
@Component({
  selector: 'kb-members',
  imports: [
    DatePipe,
    MatCard,
    MatCardContent,
    MatCell,
    MatCellDef,
    MatColumnDef,
    MatFormField,
    MatHeaderCell,
    MatHeaderCellDef,
    MatHeaderRow,
    MatHeaderRowDef,
    MatIcon,
    MatIconButton,
    MatInput,
    MatLabel,
    MatOption,
    MatPaginator,
    MatPrefix,
    MatRow,
    MatRowDef,
    MatSelect,
    MatSort,
    MatSortHeader,
    MatTable,
    MatTooltip,
    PageHeaderComponent,
    RoleBadgeComponent,
    TranslatePipe,
  ],
  templateUrl: './members.component.html',
})
export class MembersComponent implements OnInit {
  protected readonly members = this._membersFacade.members;
  protected readonly totalCount = this._membersFacade.totalCount;
  protected readonly query = this._membersFacade.query;
  protected readonly loading = this._membersFacade.loading;
  protected readonly language = this._preferencesFacade.language;
  protected readonly roles = TENANT_ROLES;
  protected readonly roleLabels = ROLE_LABELS;
  protected readonly columns = [EMAIL_COLUMN, 'role', JOINED_COLUMN, 'actions'];
  protected readonly emailColumn = EMAIL_COLUMN;
  protected readonly joinedColumn = JOINED_COLUMN;
  protected readonly pageSizes = PAGE_SIZES;

  constructor(
    private readonly _membersFacade: MembersFacade,
    private readonly _preferencesFacade: PreferencesFacade,
    private readonly _dialog: MatDialog,
  ) {}

  public ngOnInit(): void {
    void this._load({});
  }

  protected sortColumn(): string {
    return EMAIL_SORTS.includes(this._membersFacade.query().sort)
      ? EMAIL_COLUMN
      : JOINED_COLUMN;
  }

  protected sortDirection(): 'asc' | 'desc' {
    const sort = this._membersFacade.query().sort;
    return sort === 'EmailDesc' || sort === 'JoinedAtDesc' ? 'desc' : 'asc';
  }

  protected search(event: Event, text: string): void {
    event.preventDefault();
    void this._load({ search: text, offset: 0 });
  }

  protected filter(roles: readonly TenantRole[]): void {
    void this._load({ roles, offset: 0 });
  }

  protected changePage(page: PageEvent): void {
    void this._load({
      offset: page.pageIndex * page.pageSize,
      limit: page.pageSize,
    });
  }

  protected changeSort(sort: Sort): void {
    const [ascending, descending] =
      sort.active === EMAIL_COLUMN ? EMAIL_SORTS : JOINED_SORTS;
    void this._load({
      sort: sort.direction === DESCENDING ? descending : ascending,
      offset: 0,
    });
  }

  protected changeRole(member: Member): void {
    this._dialog.open(ChangeRoleDialogComponent, { data: member });
  }

  protected changeLlmAccess(member: Member): void {
    this._dialog.open(MemberLlmAccessDialogComponent, { data: member });
  }

  protected transferOwnership(member: Member): void {
    this._dialog.open(TransferOwnershipDialogComponent, { data: member });
  }

  protected async remove(member: Member): Promise<void> {
    const confirmed: unknown = await firstValueFrom(
      this._dialog
        .open(RemoveMemberDialogComponent, { data: member })
        .afterClosed(),
    );
    if (confirmed !== true) {
      return;
    }
    await this._membersFacade.remove(member).catch(() => undefined);
  }

  private _load(changes: Partial<MembersQuery>): Promise<void> {
    return this._membersFacade
      .search({ ...this._membersFacade.query(), ...changes })
      .catch(() => undefined);
  }
}
