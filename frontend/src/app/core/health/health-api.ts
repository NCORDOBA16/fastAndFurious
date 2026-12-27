import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ApiClientError } from '../../domain/models/api-response.model';
import { HealthHttpResult } from '../../domain/models/health.model';
import { apiUrl } from '../http/api-url';
import { parseHealthBody } from './health-payload';

@Service()
export class HealthApi {
  private readonly http = inject(HttpClient);

  async probe(path: string): Promise<HealthHttpResult> {
    try {
      const response = await firstValueFrom(this.http.get(apiUrl(path), { observe: 'response' }));
      return {
        reachable: true,
        status: response.status,
        body: parseHealthBody(response.body),
      };
    } catch (error: unknown) {
      return this.fromError(error);
    }
  }

  private fromError(error: unknown): HealthHttpResult {
    if (error instanceof ApiClientError) {
      return {
        reachable: error.httpCode !== 0,
        status: error.httpCode || 0,
        body: error.payload ?? {
          succeeded: false,
          httpCode: error.httpCode,
          message: error.message,
          data: null,
          errors: error.errors,
        },
      };
    }
    if (error instanceof HttpErrorResponse) {
      return {
        reachable: error.status !== 0,
        status: error.status,
        body: error.status === 0 ? null : parseHealthBody(error.error),
      };
    }
    return { reachable: false, status: 0, body: null };
  }
}
