import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { vi } from 'vitest';
import { unwrapInterceptor } from '../../../core/http/unwrap-interceptor';
import { Reporte } from './reporte';

describe('Reporte', () => {
  let fixture: ComponentFixture<Reporte>;
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Reporte],
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([unwrapInterceptor])),
        provideHttpClientTesting(),
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(Reporte);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('loads the grid with remesa filter, pagination and Bogota date column', async () => {
    fixture.detectChanges();
    const req = httpMock.expectOne((request) => request.url === '/api/ventas');
    expect(req.request.params.get('page')).toBe('1');
    expect(req.request.params.get('pageSize')).toBe('10');
    req.flush({
      errors: null,
      message: null,
      succeeded: true,
      httpCode: 200,
      data: {
        items: [
          {
            id: 'v1',
            numeroRemesa: 1000001,
            origen: 'Bogotá',
            destino: 'Medellín',
            pesoKg: 4,
            valorDeclarado: 80000,
            soldAtUtc: '2026-12-26T15:00:00Z',
            total: 54085.5,
          },
        ],
        totalCount: 1,
        page: 1,
        pageSize: 10,
      },
    });
    await vi.waitFor(() => {
      expect((fixture.nativeElement as HTMLElement).textContent).toContain('1000001');
    });
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Bogotá');
    expect(text).toContain('Imprimir Guía');
    expect(text).toContain('Imprimir Factura');
    expect(text).toContain('Fecha');
    expect(text).toContain('Total');
  });
});
