import { DatePipe } from '@angular/common';
import { Component, OnInit } from '@angular/core';
import { MatButton, MatIconButton } from '@angular/material/button';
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
  Invitation,
  INVITATION_STATUSES,
  InvitationSort,
  InvitationsFacade,
  InvitationsQuery,
  InvitationStatus,
} from '#kb-agent/admin/data-access/invitations';
import { PreferencesFacade } from '#kb-agent/shared/data-access/preferences';
import { BadgeComponent } from '#kb-agent/shared/ui/badge';
import { PageHeaderComponent } from '#kb-agent/shared/ui/page-header';
import {
  InvitationBadge,
  ROLE_BADGES,
  STATUS_BADGES,
} from '../invitation-badges';
import { InviteDialogComponent } from '../invite-dialog/invite-dialog.component';
import { RevokeInvitationDialogComponent } from '../revoke-invitation-dialog/revoke-invitation-dialog.component';

const PAGE_SIZES = [10, 20, 50] as const;
const EMAIL_COLUMN = 'email';
const CREATED_COLUMN = 'created';
const DESCENDING = 'desc';

const EMAIL_SORTS: readonly [InvitationSort, InvitationSort] = [
  'EmailAsc',
  'EmailDesc',
];
const CREATED_SORTS: readonly [InvitationSort, InvitationSort] = [
  'CreatedAtAsc',
  'CreatedAtDesc',
];

/**
 * The invitations page: the invitations to join the tenant, searched by address, filtered by state, sorted and paged,
 * with their role, state, sending and expiry dates; new invitations are sent from a dialog, and pending ones can be
 * revoked after a confirmation.
 */
@Component({
  selector: 'kb-invitations',
  imports: [
    BadgeComponent,
    DatePipe,
    MatButton,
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
    TranslatePipe,
  ],
  templateUrl: './invitations.component.html',
})
export class InvitationsComponent implements OnInit {
  protected readonly invitations = this._invitationsFacade.invitations;
  protected readonly totalCount = this._invitationsFacade.totalCount;
  protected readonly query = this._invitationsFacade.query;
  protected readonly loading = this._invitationsFacade.loading;
  protected readonly language = this._preferencesFacade.language;
  protected readonly statuses = INVITATION_STATUSES;
  protected readonly columns = [
    EMAIL_COLUMN,
    'role',
    'status',
    CREATED_COLUMN,
    'expires',
    'actions',
  ];
  protected readonly emailColumn = EMAIL_COLUMN;
  protected readonly createdColumn = CREATED_COLUMN;
  protected readonly pageSizes = PAGE_SIZES;

  constructor(
    private readonly _invitationsFacade: InvitationsFacade,
    private readonly _preferencesFacade: PreferencesFacade,
    private readonly _dialog: MatDialog,
  ) {}

  public ngOnInit(): void {
    void this._load({});
  }

  protected statusBadge(invitation: Invitation): InvitationBadge {
    return STATUS_BADGES[invitation.status];
  }

  protected roleBadge(invitation: Invitation): InvitationBadge {
    return ROLE_BADGES[invitation.role];
  }

  protected sortColumn(): string {
    return EMAIL_SORTS.includes(this._invitationsFacade.query().sort)
      ? EMAIL_COLUMN
      : CREATED_COLUMN;
  }

  protected sortDirection(): 'asc' | 'desc' {
    const sort = this._invitationsFacade.query().sort;
    return sort === 'EmailDesc' || sort === 'CreatedAtDesc' ? 'desc' : 'asc';
  }

  protected search(event: Event, text: string): void {
    event.preventDefault();
    void this._load({ search: text, offset: 0 });
  }

  protected filter(statuses: readonly InvitationStatus[]): void {
    void this._load({ statuses, offset: 0 });
  }

  protected changePage(page: PageEvent): void {
    void this._load({
      offset: page.pageIndex * page.pageSize,
      limit: page.pageSize,
    });
  }

  protected changeSort(sort: Sort): void {
    const [ascending, descending] =
      sort.active === EMAIL_COLUMN ? EMAIL_SORTS : CREATED_SORTS;
    void this._load({
      sort: sort.direction === DESCENDING ? descending : ascending,
      offset: 0,
    });
  }

  protected invite(): void {
    this._dialog.open(InviteDialogComponent);
  }

  protected async revoke(invitation: Invitation): Promise<void> {
    const confirmed: unknown = await firstValueFrom(
      this._dialog
        .open(RevokeInvitationDialogComponent, { data: invitation })
        .afterClosed(),
    );
    if (confirmed !== true) {
      return;
    }
    await this._invitationsFacade.revoke(invitation).catch(() => undefined);
  }

  private _load(changes: Partial<InvitationsQuery>): Promise<void> {
    return this._invitationsFacade
      .search({ ...this._invitationsFacade.query(), ...changes })
      .catch(() => undefined);
  }
}
