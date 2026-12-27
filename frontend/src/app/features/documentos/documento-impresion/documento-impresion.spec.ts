import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { vi } from 'vitest';
import { unwrapInterceptor } from '../../../core/http/unwrap-interceptor';
import { DocumentoImpresion } from './documento-impresion';

describe('DocumentoImpresion', () => {
  it('loads a persisted sale for reprint', async () => {
    await TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'documentos/:tipo/:id', component: DocumentoImpresion }]),
        provideHttpClient(withInterceptors([unwrapInterceptor])),
        provideHttpClientTesting(),
      ],
    }).compileComponents();

    const httpMock = TestBed.inject(HttpTestingController);
    const harness = await RouterTestingHarness.create();
    const navigate = TestBed.inject(Router);
    const navigation = harness.navigateByUrl('/documentos/factura/v1');
    let req = httpMock.match('/api/ventas/v1')[0];
    await vi.waitFor(() => {
      const pending = httpMock.match('/api/ventas/v1');
      expect(pending.length).toBe(1);
      req = pending[0];
    });
    req.flush({
      errors: null,
      message: null,
      succeeded: true,
      httpCode: 200,
      data: {
        id: 'v1',
        numeroRemesa: 1000001,
        soldAtUtc: '2026-12-26T15:00:00Z',
        origenCiudadNombre: 'Bogotá',
        destinoCiudadNombre: 'Cali',
        remitente: {
          tipoDocumento: 'CC',
          numeroDocumento: '123456',
          primerNombre: 'Ana',
          segundoNombre: '',
          primerApellido: 'Pérez',
          segundoApellido: '',
          direccion: 'Calle 1',
          telefono: '3001234567',
        },
        destinatario: {
          tipoDocumento: 'CC',
          numeroDocumento: '654321',
          primerNombre: 'Luis',
          segundoNombre: '',
          primerApellido: 'Gómez',
          segundoApellido: '',
          direccion: 'Calle 2',
          telefono: '3101234567',
        },
        pesoKg: 4,
        volumenM3: 0.024,
        valorDeclarado: 80000,
        valorBruto: 45000,
        iva: 8635.5,
        total: 54085.5,
      },
    });
    await navigation;
    await vi.waitFor(() => {
      expect(harness.routeNativeElement?.textContent).toContain('Factura de venta');
    });
    expect(harness.routeNativeElement?.textContent).toContain('1000001');
    expect(harness.routeNativeElement?.textContent).toContain('Ana');
    expect(navigate.url).toContain('/documentos/factura/v1');
    httpMock.verify();
  });
});
