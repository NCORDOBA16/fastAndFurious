import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { VentasApi } from './ventas-api';

describe('VentasApi', () => {
  it('requests sales with page, pageSize and remesa', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    const api = TestBed.inject(VentasApi);
    const httpMock = TestBed.inject(HttpTestingController);
    const pending = firstValueFrom(api.list(2, 10, '1000001'));
    const req = httpMock.expectOne((request) => request.url === '/api/ventas');
    expect(req.request.params.get('page')).toBe('2');
    expect(req.request.params.get('remesa')).toBe('1000001');
    req.flush({ items: [], totalCount: 0, page: 2, pageSize: 10 });
    await pending;
    httpMock.verify();
  });

  it('loads a persisted sale by id', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    const api = TestBed.inject(VentasApi);
    const httpMock = TestBed.inject(HttpTestingController);
    const pending = firstValueFrom(api.getById('v1'));
    httpMock.expectOne('/api/ventas/v1').flush({ id: 'v1', numeroRemesa: 1000001 });
    const venta = await pending;
    expect(venta.numeroRemesa).toBe(1000001);
    httpMock.verify();
  });
});
