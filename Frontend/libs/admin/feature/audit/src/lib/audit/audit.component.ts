import { DatePipe } from '@angular/common';
import { Component, computed, OnInit } from '@angular/core';
import { MatCard, MatCardContent } from '@angular/material/card';
import {
  MatDatepickerToggle,
  MatDateRangeInput,
  MatDateRangePicker,
  MatEndDate,
  MatStartDate,
} from '@angular/material/datepicker';
import {
  MatFormField,
  MatLabel,
  MatPrefix,
  MatSuffix,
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
import {
  AUDIT_ACTIONS,
  AuditAction,
  AuditEvent,
  AuditFacade,
  AuditQuery,
} from '#kb-agent/admin/data-access/audit';
import { PreferencesFacade } from '#kb-agent/shared/data-access/preferences';
import { provideLocalizedDateAdapter } from '#kb-agent/shared/feature/shell';
import { PageHeaderComponent } from '#kb-agent/shared/ui/page-header';
import { ACTION_LABELS, ACTOR_LABELS, ENTITY_LABELS } from './audit-labels';

const PAGE_SIZES = [10, 20, 50] as const;
const OCCURRED_COLUMN = 'occurred';
const DESCENDING = 'desc';

/**
 * The audit trail page: the events of the tenant, searched by the address of their actor, filtered by action and
 * period, sorted by time and paged, with their action, actor, kind of entity and time.
 */
@Component({
  selector: 'kb-audit',
  imports: [
    DatePipe,
    MatCard,
    MatCardContent,
    MatCell,
    MatCellDef,
    MatColumnDef,
    MatDateRangeInput,
    MatDateRangePicker,
    MatDatepickerToggle,
    MatEndDate,
    MatFormField,
    MatHeaderCell,
    MatHeaderCellDef,
    MatHeaderRow,
    MatHeaderRowDef,
    MatIcon,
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
    MatStartDate,
    MatSuffix,
    MatTable,
    MatTooltip,
    PageHeaderComponent,
    TranslatePipe,
  ],
  templateUrl: './audit.component.html',
  providers: [provideLocalizedDateAdapter()],
})
export class AuditComponent implements OnInit {
  protected readonly events = this._auditFacade.events;
  protected readonly totalCount = this._auditFacade.totalCount;
  protected readonly query = this._auditFacade.query;
  protected readonly loading = this._auditFacade.loading;
  protected readonly language = this._preferencesFacade.language;
  protected readonly filtered = computed(() => {
    const query = this._auditFacade.query();
    return (
      query.search.trim() !== '' ||
      query.actions.length > 0 ||
      query.firstDay !== null ||
      query.lastDay !== null
    );
  });
  protected readonly actions = AUDIT_ACTIONS;
  protected readonly actionLabels = ACTION_LABELS;
  protected readonly columns = ['action', 'actor', 'entity', OCCURRED_COLUMN];
  protected readonly occurredColumn = OCCURRED_COLUMN;
  protected readonly pageSizes = PAGE_SIZES;

  constructor(
    private readonly _auditFacade: AuditFacade,
    private readonly _preferencesFacade: PreferencesFacade,
  ) {}

  public ngOnInit(): void {
    void this._load({});
  }

  protected sortDirection(): 'asc' | 'desc' {
    return this._auditFacade.query().sort === 'OccurredAtAsc' ? 'asc' : 'desc';
  }

  protected actionLabel(event: AuditEvent): string {
    return ACTION_LABELS[event.action];
  }

  protected entityLabel(event: AuditEvent): string {
    return ENTITY_LABELS[event.entityType];
  }

  protected actorLabel(event: AuditEvent): string | null {
    return event.actorType === 'User' && event.actorEmail !== null
      ? null
      : ACTOR_LABELS[event.actorType];
  }

  protected search(event: Event, text: string): void {
    event.preventDefault();
    void this._load({ search: text, offset: 0 });
  }

  protected filter(actions: readonly AuditAction[]): void {
    void this._load({ actions, offset: 0 });
  }

  protected changeFirstDay(firstDay: Date | null): void {
    void this._load({ firstDay, offset: 0 });
  }

  protected changeLastDay(lastDay: Date | null): void {
    void this._load({ lastDay, offset: 0 });
  }

  protected changePage(page: PageEvent): void {
    void this._load({
      offset: page.pageIndex * page.pageSize,
      limit: page.pageSize,
    });
  }

  protected changeSort(sort: Sort): void {
    void this._load({
      sort: sort.direction === DESCENDING ? 'OccurredAtDesc' : 'OccurredAtAsc',
      offset: 0,
    });
  }

  private _load(changes: Partial<AuditQuery>): Promise<void> {
    return this._auditFacade
      .search({ ...this._auditFacade.query(), ...changes })
      .catch(() => undefined);
  }
}
