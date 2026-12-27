import { TestBed } from '@angular/core/testing';
import { AuthStore } from './auth-store';

describe('AuthStore', () => {
  let store: AuthStore;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    store = TestBed.inject(AuthStore);
  });

  it('keeps the access token in memory only', () => {
    expect(store.isAuthenticated()).toBe(false);
    store.setSession('token-1', 'operador');
    expect(store.accessToken()).toBe('token-1');
    expect(store.userName()).toBe('operador');
    expect(store.isAuthenticated()).toBe(true);
    store.clearSession();
    expect(store.accessToken()).toBeNull();
    expect(store.isAuthenticated()).toBe(false);
  });
});
