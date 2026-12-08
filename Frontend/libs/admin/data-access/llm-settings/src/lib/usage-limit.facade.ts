import { Injectable, Signal, signal } from '@angular/core';
import { GetUsageLimitResponse } from './schemas/get-usage-limit.schema';
import { UsageLimitApiService } from './usage-limit-api.service';

/**
 * The monthly usage limit of the current tenant, with the estimated cost of the models it spent in the current month.
 */
export type UsageLimit = GetUsageLimitResponse;

/**
 * The monthly usage limit of the current tenant, with its management.
 */
@Injectable({ providedIn: 'root' })
export class UsageLimitFacade {
  /**
   * The usage limit last loaded, or `null` before the first load.
   */
  public readonly usageLimit: Signal<UsageLimit | null>;

  private readonly _usageLimit = signal<UsageLimit | null>(null);

  constructor(private readonly _usageLimitApiService: UsageLimitApiService) {
    this.usageLimit = this._usageLimit.asReadonly();
  }

  /**
   * Loads the usage limit of the current tenant.
   *
   * @returns Resolves when the usage limit is loaded.
   */
  public async load(): Promise<void> {
    await this._load();
  }

  /**
   * Saves the monthly usage limit of the tenant, then reloads it.
   *
   * @param monthlyLimitUsd The limit in US dollars, or `null` for no limit.
   * @returns Resolves when the limit is saved; rejects with an `ApiProblemError` when the limit is not a valid amount.
   */
  public async save(monthlyLimitUsd: number | null): Promise<void> {
    await this._usageLimitApiService.updateUsageLimit({ monthlyLimitUsd });
    await this._load();
  }

  private async _load(): Promise<void> {
    this._usageLimit.set(await this._usageLimitApiService.getUsageLimit());
  }
}
