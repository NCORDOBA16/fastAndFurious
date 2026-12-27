import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { CatalogoApi } from './catalogo-api';

describe('CatalogoApi', () => {
  it('loads cities from the API', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    const api = TestBed.inject(CatalogoApi);
    const httpMock = TestBed.inject(HttpTestingController);
    const pending = firstValueFrom(api.getCiudades());
    httpMock.expectOne('/api/ciudades').flush([{ codigo: '76001', nombre: 'Cali', departamento: 'Valle' }]);
    const ciudades = await pending;
    expect(ciudades[0].nombre).toBe('Cali');
    httpMock.verify();
  });

  it('loads business parameters from the API', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    const api = TestBed.inject(CatalogoApi);
    const httpMock = TestBed.inject(HttpTestingController);
    const pending = firstValueFrom(api.getParametros());
    httpMock.expectOne('/api/parametros').flush({
      parametros: [
        { clave: 'TarifaBase', valor: 45000 },
        { clave: 'PesoBaseKg', valor: 5 },
        { clave: 'ValorKgAdicional', valor: 2000 },
        { clave: 'IvaTasa', valor: 0.19 },
        { clave: 'TopeValorDeclarado', valor: 1500000 },
        { clave: 'TopeVolumenM3', valor: 1.2 },
      ],
      rangos: [],
    });
    const parametros = await pending;
    expect(parametros.topeValorDeclarado).toBe(1500000);
    expect(parametros.iva).toBe(0.19);
    httpMock.verify();
  });
});
