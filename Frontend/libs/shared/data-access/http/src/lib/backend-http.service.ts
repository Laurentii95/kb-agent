import { HttpClient } from '@angular/common/http';
import { inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import * as z from 'zod';

const INTERNAL_API_PREFIX = '/api/internal';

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

  private _url(path: string): string {
    return `${INTERNAL_API_PREFIX}${this._routeGroup}${path}`;
  }
}
