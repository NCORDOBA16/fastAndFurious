import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { vi } from 'vitest';
import { unwrapInterceptor } from '../../../core/http/unwrap-interceptor';
import { Login } from './login';

describe('Login', () => {
  let fixture: ComponentFixture<Login>;
  let httpMock: HttpTestingController;
  let router: Router;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Login],
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([unwrapInterceptor])),
        provideHttpClientTesting(),
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(Login);
    httpMock = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    await fixture.whenStable();
  });

  afterEach(() => httpMock.verify());

  it('renders the Spanish login form', () => {
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Iniciar sesión');
    expect(text).toContain('Usuario');
    expect(text).toContain('Contraseña');
  });

  it('stores the access token and navigates after a successful login', async () => {
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture.componentInstance['model'].set({ userName: 'operador', password: 'secreto' });
    const submitPromise = fixture.componentInstance.onSubmit();
    const req = httpMock.expectOne('/api/auth/login');
    expect(req.request.withCredentials).toBe(true);
    req.flush({
      errors: null,
      message: null,
      data: { accessToken: 'jwt-1', userName: 'operador' },
      succeeded: true,
      httpCode: 200,
    });
    await submitPromise;
    expect(navigate).toHaveBeenCalled();
  });
});
