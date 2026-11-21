import { Injectable } from '@angular/core';
import { BackendHttpService } from '#kb-agent/shared/data-access/http';
import { GET_INFO_RESPONSE, GetInfoResponse } from './schemas/get-info.schema';

const INFO_ROUTE_GROUP = '/info';

/**
 * Calls the endpoints of the backend info route group.
 */
@Injectable({ providedIn: 'root' })
export class InfoApiService extends BackendHttpService {
  constructor() {
    super(INFO_ROUTE_GROUP);
  }

  /**
   * Reads the information about the running build.
   *
   * @returns The version of the running build.
   */
  public getInfo(): Promise<GetInfoResponse> {
    return this.get('', GET_INFO_RESPONSE);
  }
}
