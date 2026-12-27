import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { vi } from 'vitest';
import { AuthStore } from '../core/auth/auth-store';
import { unwrapInterceptor } from '../core/http/unwrap-interceptor';
import { Admision } from './admision/admision/admision';
import { AdmisionStore } from './admision/admision-store';
import { Login } from './login/login/login';
import { Reporte } from './reporte/reporte/reporte';
import { Shell } from '../shared/layout/shell/shell';

describe('UI extra coverage', () => {
  it('filters admission inputs and confirms a sale', async () => {
    await TestBed.configureTestingModule({
      imports: [Admision],
      providers: [provideRouter([]), provideHttpClient(withInterceptors([unwrapInterceptor])), provideHttpClientTesting()],
    }).compileComponents();
    const fixture: ComponentFixture<Admision> = TestBed.createComponent(Admision);
    const httpMock = TestBed.inject(HttpTestingController);
    const store = TestBed.inject(AdmisionStore);
    fixture.detectChanges();
    httpMock.expectOne('/api/ciudades').flush({ errors: null, message: null, succeeded: true, httpCode: 200, data: [] });
    httpMock.expectOne('/api/parametros').flush({
      errors: null, message: null, succeeded: true, httpCode: 200,
      data: { tarifaBase: 1, pesoBaseKg: 5, valorKgAdicional: 1, iva: 0.19, topeValorDeclarado: 1500000, topeVolumenM3: 1.2, rangos: [] },
    });
    const component = fixture.componentInstance;
    component.onTipo('remitente', 'CC');
    component.onParte('remitente', 'numeroDocumento', '12ab3456');
    component.onParte('remitente', 'primerNombre', 'Ana3');
    component.onParte('remitente', 'direccion', 'Calle 1 # 2-3 @');
    component.onParte('remitente', 'telefono', '3001234567xx');
    component.onDimension('largoM', '0,4');
    component.onValor('80000');
    expect(store.form().remitente.numeroDocumento).toBe('123456');
    expect(store.form().remitente.primerNombre).toBe('Ana');
    expect(store.form().largoM).toBe(0.4);
    store.parametros.set({
      tarifaBase: 45000, pesoBaseKg: 5, valorKgAdicional: 2000, iva: 0.19, topeValorDeclarado: 1500000, topeVolumenM3: 1.2, rangos: [],
    });
    store.patchForm({
      origenCiudadCodigo: '11001', destinoCiudadCodigo: '05001', largoM: 0.4, anchoM: 0.3, altoM: 0.2, pesoKg: 4, valorDeclarado: 80000,
    });
    store.patchParte('remitente', {
      tipoDocumento: 'CC', numeroDocumento: '123456', primerNombre: 'Ana', primerApellido: 'Pérez', direccion: 'Calle 1 # 2-3', telefono: '3001234567',
    });
    store.patchParte('destinatario', {
      tipoDocumento: 'CC', numeroDocumento: '654321', primerNombre: 'Luis', primerApellido: 'Gómez', direccion: 'Calle 8 # 9-10', telefono: '3101234567',
    });
    TestBed.flushEffects();
    await new Promise((resolve) => setTimeout(resolve, 450));
    httpMock.expectOne('/api/cotizaciones').flush({
      errors: null, message: null, succeeded: true, httpCode: 200,
      data: { volumenM3: 0.024, valorBruto: 45000, porcentajeDeclarado: 0.01, cargoDeclarado: 450, subtotal: 45450, iva: 8635.5, total: 54085.5 },
    });
    await vi.waitFor(() => expect(store.cotizacion()?.total).toBe(54085.5));
    const confirm = store.confirmar();
    httpMock.expectOne('/api/ventas').flush({
      errors: null, message: null, succeeded: true, httpCode: 201,
      data: { id: 'v1', numeroRemesa: 1000001, total: 54085.5 },
    });
    await confirm;
    expect(store.venta()?.numeroRemesa).toBe(1000001);
    store.reset();
    httpMock.verify();
  });

  it('shows login error on invalid credentials', async () => {
    await TestBed.configureTestingModule({
      imports: [Login],
      providers: [provideRouter([]), provideHttpClient(withInterceptors([unwrapInterceptor])), provideHttpClientTesting()],
    }).compileComponents();
    const fixture = TestBed.createComponent(Login);
    const httpMock = TestBed.inject(HttpTestingController);
    fixture.componentInstance['model'].set({ userName: 'operador', password: 'mala' });
    const submitPromise = fixture.componentInstance.onSubmit();
    httpMock.expectOne('/api/auth/login').flush(
      { errors: null, message: 'Credenciales inválidas', data: null, succeeded: false, httpCode: 401 },
      { status: 401, statusText: 'Unauthorized' },
    );
    await submitPromise;
    await fixture.whenStable();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Credenciales inválidas');
    httpMock.verify();
  });

  it('filters and paginates the report', async () => {
    await TestBed.configureTestingModule({
      imports: [Reporte],
      providers: [provideRouter([]), provideHttpClient(withInterceptors([unwrapInterceptor])), provideHttpClientTesting()],
    }).compileComponents();
    const fixture = TestBed.createComponent(Reporte);
    const httpMock = TestBed.inject(HttpTestingController);
    const page = {
      errors: null, message: null, succeeded: true, httpCode: 200,
      data: { items: [], totalCount: 25, page: 1, pageSize: 10 },
    };
    fixture.detectChanges();
    httpMock.expectOne((req) => req.url === '/api/ventas').flush(page);
    await vi.waitFor(() => expect(fixture.componentInstance['cargando']()).toBe(false));
    fixture.componentInstance.onFiltro('10a00001');
    const filterPromise = fixture.componentInstance.filtrar();
    const filtered = httpMock.expectOne((req) => req.url === '/api/ventas');
    expect(filtered.request.params.get('remesa')).toBe('1000001');
    filtered.flush({ ...page, data: { items: [], totalCount: 25, page: 1, pageSize: 10 } });
    await filterPromise;
    const nextPromise = fixture.componentInstance.siguiente();
    httpMock.expectOne((req) => req.url === '/api/ventas').flush({ ...page, data: { items: [], totalCount: 25, page: 2, pageSize: 10 } });
    await nextPromise;
    const prevPromise = fixture.componentInstance.anterior();
    httpMock.expectOne((req) => req.url === '/api/ventas').flush(page);
    await prevPromise;
    await fixture.componentInstance.anterior();
    httpMock.verify();
  });

  it('logs out from the shell', async () => {
    await TestBed.configureTestingModule({
      imports: [Shell],
      providers: [provideRouter([]), provideHttpClient(withInterceptors([unwrapInterceptor])), provideHttpClientTesting()],
    }).compileComponents();
    const fixture = TestBed.createComponent(Shell);
    const httpMock = TestBed.inject(HttpTestingController);
    const router = TestBed.inject(Router);
    TestBed.inject(AuthStore).setSession('tok', 'operador');
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    const logoutPromise = fixture.componentInstance.logout();
    httpMock.expectOne('/api/auth/logout').flush({ errors: null, message: null, data: null, succeeded: true, httpCode: 200 });
    await logoutPromise;
    expect(TestBed.inject(AuthStore).isAuthenticated()).toBe(false);
    httpMock.verify();
  });
});
