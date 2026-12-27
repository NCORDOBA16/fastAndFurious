import { computed, Service, signal } from '@angular/core';

@Service()
export class AuthStore {
  private readonly accessTokenSignal = signal<string | null>(null);
  private readonly userNameSignal = signal<string | null>(null);

  readonly accessToken = this.accessTokenSignal.asReadonly();
  readonly userName = this.userNameSignal.asReadonly();
  readonly isAuthenticated = computed(() => this.accessTokenSignal() !== null);

  setSession(accessToken: string, userName: string): void {
    this.accessTokenSignal.set(accessToken);
    this.userNameSignal.set(userName);
  }

  clearSession(): void {
    this.accessTokenSignal.set(null);
    this.userNameSignal.set(null);
  }
}
