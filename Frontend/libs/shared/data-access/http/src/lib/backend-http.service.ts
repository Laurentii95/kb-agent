import { HttpClient } from '@angular/common/http';
import { inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import * as z from 'zod';

const INTERNAL_API_PREFIX = '/api/internal';
const NO_CONTENT = 204;

/**
 * Base class of the API services: calls one route group of the internal API and validates every response.
 */
export abstract class BackendHttpService {
  private readonly _httpClient = inject(HttpClient);

  /**
   * @param routeGroup The path of the route group, relative to the internal API.
   */
  protected constructor(private readonly _routeGroup: string) {}

  /**
   * Reads a resource of the route group.
   *
   * @param path The path of the endpoint, relative to the route group.
   * @param response The schema the response must match.
   * @returns The response, validated against its schema.
   */
  protected async get<T extends z.ZodType>(
    path: string,
    response: T,
  ): Promise<z.output<T>> {
    return response.parse(
      await firstValueFrom(this._httpClient.get(this._url(path))),
    );
  }

  /**
   * Reads a resource of the route group that may be absent.
   *
   * @param path The path of the endpoint, relative to the route group.
   * @param response The schema the response must match when it has content.
   * @returns The response, validated against its schema, or `null` when the endpoint answers with no content.
   */
  protected async getOrNull<T extends z.ZodType>(
    path: string,
    response: T,
  ): Promise<z.output<T> | null> {
    const result = await firstValueFrom(
      this._httpClient.get(this._url(path), { observe: 'response' }),
    );
    return result.status === NO_CONTENT ? null : response.parse(result.body);
  }

  /**
   * Sends a command to an endpoint of the route group that answers with no content.
   *
   * @param path The path of the endpoint, relative to the route group.
   * @param body The request, sent as JSON.
   * @returns Resolves when the backend accepted the command.
   */
  protected async post(path: string, body: object): Promise<void> {
    await firstValueFrom(this._httpClient.post(this._url(path), body));
  }

  private _url(path: string): string {
    return `${INTERNAL_API_PREFIX}${this._routeGroup}${path}`;
  }
}
