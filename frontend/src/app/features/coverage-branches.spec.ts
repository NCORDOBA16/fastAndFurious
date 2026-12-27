import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { vi } from 'vitest';
import { AuthStore } from '../core/auth/auth-store';
import { unwrapInterceptor } from '../core/http/unwrap-interceptor';
import { normalizeParametros } from '../core/http/payload-normalizer';
import { filterDecimalInput, filterDocumentInput, isValidPositiveDecimal } from '../domain/validators/field-validators';
import { Admision } from './admision/admision/admision';
import { AdmisionStore } from './admision/admision-store';
import { DocumentoImpresion } from './documentos/documento-impresion/documento-impresion';
import { Login } from './login/login/login';
import { Reporte } from './reporte/reporte/reporte';
import { Shell } from '../shared/layout/shell/shell';

const ventaPersistida = {
  id: 'v1',
  numeroRemesa: 1000001,
  soldAtUtc: '2026-12-26T15:00:00Z',
  origenCiudadNombre: 'Bogotá',
  destinoCiudadNombre: 'Cali',
  remitente: {
    tipoDocumento: 'CC', numeroDocumento: '123456', primerNombre: 'Ana', segundoNombre: 'María',
    primerApellido: 'Pérez', segundoApellido: '', direccion: 'Calle 1', telefono: '3001234567',
  },
  destinatario: {
    tipoDocumento: 'CC', numeroDocumento: '654321', primerNombre: 'Luis', segundoNombre: '',
    primerApellido: 'Gómez', segundoApellido: 'Ruiz', direccion: 'Calle 2', telefono: '3101234567',
  },
  pesoKg: 4, volumenM3: 0.024, valorDeclarado: 80000, valorBruto: 45000, iva: 8635.5, total: 54085.5,
};

describe('branch coverage', () => {
  it('covers remaining validator and normalizer branches', () => {
    expect(filterDocumentInput('CE', 'AB-12*345678901')).toBe('AB1234567890');
    expect(filterDecimalInput('12', 3)).toBe('12');
    expect(isValidPositiveDecimal(Number.NaN, 3)).toBe(false);
    expect(normalizeParametros({ TarifaBase: '45000', Rangos: 'no' }).tarifaBase).toBe(45000);
  });

  it('unwraps plain bodies and non-pattern HTTP errors', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors([unwrapInterceptor])), provideHttpClientTesting()],
    });
    const http = TestBed.inject(HttpClient);
    const httpMock = TestBed.inject(HttpTestingController);
    const plain = new Promise((resolve, reject) => http.get('/plain').subscribe({ next: resolve, error: reject }));
    httpMock.expectOne('/plain').flush({ ok: true });
    await expect(plain).resolves.toEqual({ ok: true });
    const failed = new Promise((resolve, reject) => http.get('/fail').subscribe({ next: resolve, error: reject }));
    httpMock.expectOne('/fail').flush('nope', { status: 500, statusText: 'err' });
    await expect(failed).rejects.toBeTruthy();
    httpMock.verify();
  });

  it('renders the remesa guide from a persisted sale', async () => {
    await TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'documentos/:tipo/:id', component: DocumentoImpresion }]),
        provideHttpClient(withInterceptors([unwrapInterceptor])),
        provideHttpClientTesting(),
      ],
    }).compileComponents();
    const httpMock = TestBed.inject(HttpTestingController);
    const harness = await RouterTestingHarness.create();
    const navigation = harness.navigateByUrl('/documentos/guia/v1');
    let req = httpMock.match('/api/ventas/v1')[0];
    await vi.waitFor(() => {
      const pending = httpMock.match('/api/ventas/v1');
      expect(pending.length).toBe(1);
      req = pending[0];
    });
    req.flush({
      errors: null, message: null, succeeded: true, httpCode: 200, data: ventaPersistida,
    });
    await navigation;
    await vi.waitFor(() => expect(harness.routeNativeElement?.textContent).toContain('Guía / Remesa'));
    expect(harness.routeNativeElement?.textContent).toContain('Ana María Pérez');
    harness.routeNativeElement?.querySelector('button')?.dispatchEvent(new Event('click'));
    httpMock.verify();
  });

  it('shows a persisted-sale load error', async () => {
    await TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'documentos/:tipo/:id', component: DocumentoImpresion }]),
        provideHttpClient(withInterceptors([unwrapInterceptor])),
        provideHttpClientTesting(),
      ],
    }).compileComponents();
    const httpMock = TestBed.inject(HttpTestingController);
    const harness = await RouterTestingHarness.create();
    const navigation = harness.navigateByUrl('/documentos/guia/missing');
    let missingReq = httpMock.match('/api/ventas/missing')[0];
    await vi.waitFor(() => {
      const pending = httpMock.match('/api/ventas/missing');
      expect(pending.length).toBe(1);
      missingReq = pending[0];
    });
    missingReq.flush(
      { errors: null, message: 'No existe', data: null, succeeded: false, httpCode: 404 },
      { status: 404, statusText: 'Not Found' },
    );
    await navigation;
    await vi.waitFor(() => expect(harness.routeNativeElement?.textContent).toContain('No existe'));
    httpMock.verify();
  });

  it('redirects blocked login attempts', async () => {
    await TestBed.configureTestingModule({
      imports: [Login],
      providers: [provideRouter([]), provideHttpClient(withInterceptors([unwrapInterceptor])), provideHttpClientTesting()],
    }).compileComponents();
    const fixture = TestBed.createComponent(Login);
    const httpMock = TestBed.inject(HttpTestingController);
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture.componentInstance['model'].set({ userName: 'operador', password: 'x' });
    const submitPromise = fixture.componentInstance.onSubmit();
    httpMock.expectOne('/api/auth/login').flush(
      { errors: ['USER_BLOCKED'], message: 'USER_BLOCKED', data: null, succeeded: false, httpCode: 403 },
      { status: 403, statusText: 'Forbidden' },
    );
    await submitPromise;
    expect(navigate).toHaveBeenCalled();
    httpMock.verify();
  });

  it('shows the remesa after confirm and handles quote errors', async () => {
    await TestBed.configureTestingModule({
      imports: [Admision],
      providers: [provideRouter([]), provideHttpClient(withInterceptors([unwrapInterceptor])), provideHttpClientTesting()],
    }).compileComponents();
    const fixture = TestBed.createComponent(Admision);
    const httpMock = TestBed.inject(HttpTestingController);
    const store = TestBed.inject(AdmisionStore);
    fixture.detectChanges();
    httpMock.expectOne('/api/ciudades').flush({ errors: null, message: null, succeeded: true, httpCode: 200, data: [] });
    httpMock.expectOne('/api/parametros').flush({
      errors: null, message: null, succeeded: true, httpCode: 200,
      data: { tarifaBase: 1, pesoBaseKg: 5, valorKgAdicional: 1, iva: 0.19, topeValorDeclarado: 1500000, topeVolumenM3: 1.2, rangos: [] },
    });
    await store.confirmar();
    store.venta.set({
      id: 'v1', numeroRemesa: 1000001, soldAtUtc: '', origenCiudadCodigo: '', destinoCiudadCodigo: '',
      origenCiudadNombre: '', destinoCiudadNombre: '', remitente: ventaPersistida.remitente as never,
      destinatario: ventaPersistida.destinatario as never, largoM: 0, anchoM: 0, altoM: 0, pesoKg: 4,
      valorDeclarado: 80000, volumenM3: 0.024, valorBruto: 1, porcentajeDeclarado: 0, cargoDeclarado: 0, subtotal: 1, iva: 1, total: 1,
    });
    await fixture.whenStable();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('1000001');
    expect(fixture.componentInstance.ciudadNombre('zzz')).toBe('zzz');

    store.reset();
    store.parametros.set({
      tarifaBase: 45000, pesoBaseKg: 5, valorKgAdicional: 2000, iva: 0.19, topeValorDeclarado: 1500000, topeVolumenM3: 1.2, rangos: [],
    });
    store.patchForm({ origenCiudadCodigo: '1', destinoCiudadCodigo: '1', largoM: 0.4, anchoM: 0.3, altoM: 0.2, pesoKg: 4, valorDeclarado: 80000 });
    store.patchParte('remitente', { tipoDocumento: 'CC', numeroDocumento: '123456', primerNombre: 'Ana', primerApellido: 'Pérez', direccion: 'Calle 1', telefono: '3001234567' });
    store.patchParte('destinatario', { tipoDocumento: 'CC', numeroDocumento: '654321', primerNombre: 'Luis', primerApellido: 'Gómez', direccion: 'Calle 2', telefono: '3101234567' });
    TestBed.flushEffects();
    await new Promise((resolve) => setTimeout(resolve, 450));
    httpMock.expectOne('/api/cotizaciones').flush(
      { errors: null, message: 'tope', data: null, succeeded: false, httpCode: 422 },
      { status: 422, statusText: 'Unprocessable' },
    );
    await vi.waitFor(() => expect(store.error()).toBeTruthy());
    httpMock.verify();
  });

  it('shows report errors and clears session if logout fails', async () => {
    await TestBed.configureTestingModule({
      imports: [Reporte, Shell],
      providers: [provideRouter([]), provideHttpClient(withInterceptors([unwrapInterceptor])), provideHttpClientTesting()],
    }).compileComponents();
    const httpMock = TestBed.inject(HttpTestingController);
    const reporte = TestBed.createComponent(Reporte);
    reporte.detectChanges();
    httpMock.expectOne((req) => req.url === '/api/ventas').flush('x', { status: 500, statusText: 'err' });
    await vi.waitFor(() => expect(reporte.componentInstance['error']()).toBeTruthy());

    const shell = TestBed.createComponent(Shell);
    const router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    TestBed.inject(AuthStore).setSession('tok', 'operador');
    const logoutPromise = shell.componentInstance.logout();
    httpMock.expectOne('/api/auth/logout').flush('x', { status: 500, statusText: 'err' });
    await logoutPromise;
    expect(TestBed.inject(AuthStore).isAuthenticated()).toBe(false);
    httpMock.verify();
  });
});
