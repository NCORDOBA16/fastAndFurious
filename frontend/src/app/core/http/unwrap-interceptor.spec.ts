import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { HttpClient } from '@angular/common/http';
import { ApiClientError } from '../../domain/models/api-response.model';
import { unwrapInterceptor } from './unwrap-interceptor';

describe('unwrapInterceptor', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([unwrapInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('unwraps succeeded data from the response pattern', () => {
    let received: unknown;
    http.get('/api/ciudades').subscribe((value) => (received = value));
    httpMock.expectOne('/api/ciudades').flush({
      errors: null,
      message: null,
      data: [{ codigo: '11001', nombre: 'Bogotá' }],
      succeeded: true,
      httpCode: 200,
    });
    expect(received).toEqual([{ codigo: '11001', nombre: 'Bogotá' }]);
  });

  it('throws ApiClientError when succeeded is false', () => {
    let captured: unknown;
    http.get('/api/ciudades').subscribe({ error: (err: unknown) => (captured = err) });
    httpMock.expectOne('/api/ciudades').flush({
      errors: ['fallo'],
      message: 'No autorizado',
      data: null,
      succeeded: false,
      httpCode: 401,
    });
    expect(captured).toBeInstanceOf(ApiClientError);
    expect((captured as ApiClientError).httpCode).toBe(401);
  });
});
