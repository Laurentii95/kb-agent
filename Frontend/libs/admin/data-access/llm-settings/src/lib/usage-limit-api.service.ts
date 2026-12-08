import { Injectable } from '@angular/core';
import {
  BackendHttpService,
  NO_CONTENT,
} from '#kb-agent/shared/data-access/http';
import {
  GET_USAGE_LIMIT_RESPONSE,
  GetUsageLimitResponse,
} from './schemas/get-usage-limit.schema';
import { UpdateUsageLimitRequest } from './schemas/update-usage-limit.schema';

const USAGE_LIMIT_ROUTE_GROUP = '/admin/usage-limit';

/**
 * Calls the endpoints of the backend usage limit route group.
 */
@Injectable({ providedIn: 'root' })
export class UsageLimitApiService extends BackendHttpService {
  constructor() {
    super(USAGE_LIMIT_ROUTE_GROUP);
  }

  /**
   * Reads the monthly usage limit of the current tenant.
   *
   * @returns The limit, the current month and the estimated cost spent in it.
   */
  public getUsageLimit(): Promise<GetUsageLimitResponse> {
    return this.get('', GET_USAGE_LIMIT_RESPONSE);
  }

  /**
   * Replaces the monthly usage limit of the current tenant.
   *
   * @param request The limit in US dollars, or `null` for no limit.
   * @returns Resolves when the limit is saved.
   */
  public updateUsageLimit(request: UpdateUsageLimitRequest): Promise<void> {
    return this.put('', request, NO_CONTENT);
  }
}
