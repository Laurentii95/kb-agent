import { Injectable } from '@angular/core';
import { BackendHttpService } from '#kb-agent/shared/data-access/http';
import {
  CREATE_TENANT_RESPONSE,
  CreateTenantRequest,
  CreateTenantResponse,
} from './schemas/create-tenant.schema';

const TENANTS_ROUTE_GROUP = '/tenants';

/**
 * Calls the endpoints of the backend tenants route group: the workspaces the signed-in user creates.
 */
@Injectable({ providedIn: 'root' })
export class TenantsApiService extends BackendHttpService {
  constructor() {
    super(TENANTS_ROUTE_GROUP);
  }

  /**
   * Creates a workspace owned by the user, which becomes the current workspace of the session.
   *
   * @param request The name of the workspace.
   * @returns The created workspace.
   */
  public createTenant(
    request: CreateTenantRequest,
  ): Promise<CreateTenantResponse> {
    return this.post('', request, CREATE_TENANT_RESPONSE);
  }
}
