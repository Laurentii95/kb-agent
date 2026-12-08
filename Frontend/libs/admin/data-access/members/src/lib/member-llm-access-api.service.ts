import { Injectable } from '@angular/core';
import {
  BackendHttpService,
  NO_CONTENT,
} from '#kb-agent/shared/data-access/http';
import {
  GET_MEMBER_LLM_ACCESS_RESPONSE,
  GetMemberLlmAccessResponse,
} from './schemas/get-member-llm-access.schema';
import { UpdateMemberLlmAccessRequest } from './schemas/update-member-llm-access.schema';

const MEMBER_LLM_ACCESS_ROUTE_GROUP = '/admin/member-llm-access';

/**
 * Calls the endpoints of the backend member model access route group.
 */
@Injectable({ providedIn: 'root' })
export class MemberLlmAccessApiService extends BackendHttpService {
  constructor() {
    super(MEMBER_LLM_ACCESS_ROUTE_GROUP);
  }

  /**
   * Reads the models a member can use and their monthly usage limit.
   *
   * @param id The identifier of the membership.
   * @returns The access of the member, with the models of the tenant to choose from.
   */
  public getMemberLlmAccess(id: string): Promise<GetMemberLlmAccessResponse> {
    return this.get(`/${id}`, GET_MEMBER_LLM_ACCESS_RESPONSE);
  }

  /**
   * Saves the models a member can use and their monthly usage limit.
   *
   * @param id The identifier of the membership.
   * @param request The new access.
   * @returns Resolves when the access is saved.
   */
  public updateMemberLlmAccess(
    id: string,
    request: UpdateMemberLlmAccessRequest,
  ): Promise<void> {
    return this.put(`/${id}`, request, NO_CONTENT);
  }
}
