import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { map, Observable } from 'rxjs';
import { LoginRequest, LoginResult } from '../../domain/models/auth.model';
import { apiUrl } from '../http/api-url';
import { normalizeLoginResult } from '../http/payload-normalizer';

@Service()
export class AuthApi {
  private readonly http = inject(HttpClient);

  login(request: LoginRequest): Observable<LoginResult> {
    return this.http
      .post<unknown>(apiUrl('/api/auth/login'), request, { withCredentials: true })
      .pipe(map((data) => normalizeLoginResult(data)));
  }

  refresh(): Observable<LoginResult> {
    return this.http
      .post<unknown>(apiUrl('/api/auth/refresh'), {}, { withCredentials: true })
      .pipe(map((data) => normalizeLoginResult(data)));
  }

  logout(): Observable<unknown> {
    return this.http.post(apiUrl('/api/auth/logout'), {}, { withCredentials: true });
  }
}
