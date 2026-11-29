import { HttpClient } from '@angular/common/http';
import { inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import * as z from 'zod';

const INTERNAL_API_PREFIX = '/api/internal';

/**
 * The query string parameters of a call, such as the page and the sort order of a search.
 */
export type QueryParams = Readonly<Record<string, string | number>>;

/**
 * The schema of a response with no content: the endpoint answers 204, and the call resolves with nothing.
 */
export const NO_CONTENT = z.null().transform(() => undefined);

/**
 * Base class of the API services: calls one route group of the internal API and validates every response against the
 * schema of the call, which also states whether the response may be empty.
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
   * @param response The schema the response must match; a nullable schema accepts an answer with no content.
   * @returns The response, validated against its schema.
   */
  protected get<T extends z.ZodType>(
    path: string,
    response: T,
  ): Promise<z.output<T>> {
    return this._send('GET', path, undefined, response);
  }

  /**
   * Sends a command to an endpoint of the route group.
   *
   * @param path The path of the endpoint, relative to the route group.
   * @param body The request, sent as JSON.
   * @param response The schema the response must match; `NO_CONTENT` when the endpoint answers with no content.
   * @param params The query string parameters, if any.
   * @returns The response, validated against its schema.
   */
  protected post<T extends z.ZodType>(
    path: string,
    body: object,
    response: T,
    params?: QueryParams,
  ): Promise<z.output<T>> {
    return this._send('POST', path, body, response, params);
  }

  /**
   * Replaces a resource of the route group with the complete record.
   *
   * @param path The path of the endpoint, relative to the route group.
   * @param body The complete record, sent as JSON.
   * @param response The schema the response must match; `NO_CONTENT` when the endpoint answers with no content.
   * @returns The response, validated against its schema.
   */
  protected put<T extends z.ZodType>(
    path: string,
    body: object,
    response: T,
  ): Promise<z.output<T>> {
    return this._send('PUT', path, body, response);
  }

  /**
   * Deletes a resource of the route group.
   *
   * @param path The path of the endpoint, relative to the route group.
   * @param response The schema the response must match; `NO_CONTENT` when the endpoint answers with no content.
   * @returns The response, validated against its schema.
   */
  protected delete<T extends z.ZodType>(
    path: string,
    response: T,
  ): Promise<z.output<T>> {
    return this._send('DELETE', path, undefined, response);
  }

  private async _send<T extends z.ZodType>(
    method: string,
    path: string,
    body: object | undefined,
    response: T,
    params?: QueryParams,
  ): Promise<z.output<T>> {
    return response.parse(
      await firstValueFrom(
        this._httpClient.request(method, this._url(path), { body, params }),
      ),
    );
  }

  private _url(path: string): string {
    return `${INTERNAL_API_PREFIX}${this._routeGroup}${path}`;
  }
}
