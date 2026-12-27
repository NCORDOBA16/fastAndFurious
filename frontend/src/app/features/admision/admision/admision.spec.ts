import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { vi } from 'vitest';
import { unwrapInterceptor } from '../../../core/http/unwrap-interceptor';
import { AdmisionStore } from '../admision-store';
import { Admision } from './admision';

describe('Admision', () => {
  let fixture: ComponentFixture<Admision>;
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Admision],
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([unwrapInterceptor])),
        provideHttpClientTesting(),
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(Admision);
    httpMock = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    httpMock.expectOne('/api/ciudades').flush({
      errors: null, message: null, succeeded: true, httpCode: 200,
      data: [{ codigo: '11001', nombre: 'Bogotá', departamento: 'Cundinamarca' }],
    });
    httpMock.expectOne('/api/parametros').flush({
      errors: null, message: null, succeeded: true, httpCode: 200,
      data: { tarifaBase: 1, pesoBaseKg: 5, valorKgAdicional: 1, iva: 0.19, topeValorDeclarado: 1500000, topeVolumenM3: 1.2, rangos: [] },
    });
    await vi.waitFor(() => {
      expect(TestBed.inject(AdmisionStore).ciudades().length).toBe(1);
    });
    await fixture.whenStable();
  });

  afterEach(() => httpMock.verify());

  it('renders sender, recipient and package sections', () => {
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Remitente');
    expect(text).toContain('Destinatario');
    expect(text).toContain('Paquete');
    expect(text).toContain('Bogotá');
  });

  it('shows why confirm stays disabled when the destination phone has 7 digits', async () => {
    const store = TestBed.inject(AdmisionStore);
    store.patchForm({
      origenCiudadCodigo: '11001',
      destinoCiudadCodigo: '11001',
      largoM: 0.4,
      anchoM: 0.3,
      altoM: 0.2,
      pesoKg: 4,
      valorDeclarado: 80000,
    });
    store.patchParte('remitente', {
      tipoDocumento: 'CC',
      numeroDocumento: '1234567890',
      primerNombre: 'Richard',
      primerApellido: 'Cordoba',
      direccion: 'cra 99 #69a-81',
      telefono: '3168786031',
    });
    store.patchParte('destinatario', {
      tipoDocumento: 'CC',
      numeroDocumento: '1098765432',
      primerNombre: 'Juan',
      primerApellido: 'Castro',
      direccion: 'cra 2a #72-12',
      telefono: '4331304',
    });
    fixture.detectChanges();
    await fixture.whenStable();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('El teléfono debe tener exactamente 10 dígitos.');
    expect(text).toContain('Destinatario: El teléfono debe tener exactamente 10 dígitos.');
    expect((fixture.nativeElement as HTMLElement).querySelector('button.btn')?.textContent).toContain('Confirmar venta');
    expect(((fixture.nativeElement as HTMLElement).querySelector('button[type="submit"]') as HTMLButtonElement).disabled).toBe(true);
  });
});
