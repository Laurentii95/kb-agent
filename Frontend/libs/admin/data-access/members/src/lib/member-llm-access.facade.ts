import { Injectable, Signal, signal } from '@angular/core';
import { MemberLlmAccessApiService } from './member-llm-access-api.service';
import { GetMemberLlmAccessResponse } from './schemas/get-member-llm-access.schema';
import { UpdateMemberLlmAccessRequest } from './schemas/update-member-llm-access.schema';

/**
 * The models a member can use and their monthly usage limit, with what they spent in the current month and the models
 * of the tenant to choose from.
 */
export type MemberLlmAccess = GetMemberLlmAccessResponse;

/**
 * The models a member can use and their monthly usage limit, as an administrator changes them.
 */
export type MemberLlmAccessChange = UpdateMemberLlmAccessRequest;

/**
 * The model access of one member of the current tenant at a time, with its management.
 */
@Injectable({ providedIn: 'root' })
export class MemberLlmAccessFacade {
  /**
   * The access last loaded, or `null` before the first load.
   */
  public readonly access: Signal<MemberLlmAccess | null>;

  private readonly _access = signal<MemberLlmAccess | null>(null);

  constructor(
    private readonly _memberLlmAccessApiService: MemberLlmAccessApiService,
  ) {
    this.access = this._access.asReadonly();
  }

  /**
   * Loads the model access of a member, forgetting the one loaded before.
   *
   * @param membershipId The identifier of the membership.
   * @returns Resolves when the access is loaded.
   */
  public async load(membershipId: string): Promise<void> {
    this._access.set(null);
    this._access.set(
      await this._memberLlmAccessApiService.getMemberLlmAccess(membershipId),
    );
  }

  /**
   * Saves the model access of a member.
   *
   * @param membershipId The identifier of the membership.
   * @param change The new access.
   * @returns Resolves when the access is saved; rejects with an `ApiProblemError` when the backend refuses it.
   */
  public async save(
    membershipId: string,
    change: MemberLlmAccessChange,
  ): Promise<void> {
    await this._memberLlmAccessApiService.updateMemberLlmAccess(
      membershipId,
      change,
    );
  }
}
