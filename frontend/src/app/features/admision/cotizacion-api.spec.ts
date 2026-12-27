import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { emptyParte } from '../../domain/models/parte.model';
import { CotizacionApi } from './cotizacion-api';

describe('CotizacionApi', () => {
  it('posts a quote without client totals', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    const api = TestBed.inject(CotizacionApi);
    const httpMock = TestBed.inject(HttpTestingController);
    const pending = firstValueFrom(
      api.cotizar({
        origenCiudadCodigo: '11001',
        destinoCiudadCodigo: '11001',
        remitente: emptyParte(),
        destinatario: emptyParte(),
        largoM: 0.4,
        anchoM: 0.3,
        altoM: 0.2,
        pesoKg: 4,
        valorDeclarado: 80000,
      }),
    );
    const req = httpMock.expectOne('/api/cotizaciones');
    expect(req.request.body.total).toBeUndefined();
    expect(req.request.body.paquete.pesoKg).toBe(4);
    expect(req.request.body.paquete.valorDeclarado).toBe(80000);
    req.flush({ valorBruto: 45000, cargoDeclarado: 450, subtotal: 45450, iva: 8635.5, total: 54085.5, volumenM3: 0.024, porcentajeDeclarado: 0.01 });
    const result = await pending;
    expect(result.total).toBe(54085.5);
    httpMock.verify();
  });

  it('posts a sale confirmation', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    const api = TestBed.inject(CotizacionApi);
    const httpMock = TestBed.inject(HttpTestingController);
    const pending = firstValueFrom(
      api.confirmarVenta({
        origenCiudadCodigo: '11001',
        destinoCiudadCodigo: '05001',
        remitente: emptyParte(),
        destinatario: emptyParte(),
        largoM: 0.4,
        anchoM: 0.3,
        altoM: 0.2,
        pesoKg: 4,
        valorDeclarado: 80000,
      }),
    );
    const req = httpMock.expectOne('/api/ventas');
    expect(req.request.body.paquete.largoM).toBe(0.4);
    req.flush({ id: 'v1', numeroRemesa: 1000001, total: 54085.5 });
    const venta = await pending;
    expect(venta.numeroRemesa).toBe(1000001);
    httpMock.verify();
  });
});
