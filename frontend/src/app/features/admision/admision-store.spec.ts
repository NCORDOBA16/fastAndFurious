import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AdmisionStore } from './admision-store';

function fillValidForm(store: AdmisionStore): void {
  store.patchForm({
    origenCiudadCodigo: '11001',
    destinoCiudadCodigo: '05001',
    largoM: 0.4,
    anchoM: 0.3,
    altoM: 0.2,
    pesoKg: 4,
    valorDeclarado: 80000,
  });
  store.patchParte('remitente', {
    tipoDocumento: 'CC',
    numeroDocumento: '123456',
    primerNombre: 'Ana',
    primerApellido: 'Pérez',
    direccion: 'Calle 1 # 2-3',
    telefono: '3001234567',
  });
  store.patchParte('destinatario', {
    tipoDocumento: 'CE',
    numeroDocumento: 'AB123456',
    primerNombre: 'Luis',
    primerApellido: 'Gómez',
    direccion: 'Carrera 8 # 9-10',
    telefono: '3101234567',
  });
}

describe('AdmisionStore', () => {
  let store: AdmisionStore;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    store = TestBed.inject(AdmisionStore);
    httpMock = TestBed.inject(HttpTestingController);
    store.parametros.set({
      tarifaBase: 45000,
      pesoBaseKg: 5,
      valorKgAdicional: 2000,
      iva: 0.19,
      topeValorDeclarado: 1500000,
      topeVolumenM3: 1.2,
      rangos: [],
    });
  });

  afterEach(() => httpMock.verify());

  it('computes volume from dimensions and blocks confirm when volume exceeds the API cap', () => {
    fillValidForm(store);
    store.patchForm({ largoM: 1.1, anchoM: 1.1, altoM: 1 });
    expect(store.volumenM3()).toBeCloseTo(1.21);
    expect(store.topeVolumenExcedido()).toBe(true);
    expect(store.puedeConfirmar()).toBe(false);
  });

  it('blocks confirm when declared value exceeds the API cap', () => {
    fillValidForm(store);
    store.patchForm({ valorDeclarado: 1500001 });
    expect(store.topeValorExcedido()).toBe(true);
    expect(store.puedeConfirmar()).toBe(false);
  });

  it('debounces POST /cotizaciones when the form is valid', async () => {
    fillValidForm(store);
    TestBed.flushEffects();
    await new Promise((resolve) => setTimeout(resolve, 450));
    const req = httpMock.expectOne('/api/cotizaciones');
    expect(req.request.method).toBe('POST');
    req.flush({
      volumenM3: 0.024,
      valorBruto: 45000,
      porcentajeDeclarado: 0.01,
      cargoDeclarado: 450,
      subtotal: 45450,
      iva: 8635.5,
      total: 54085.5,
    });
    await Promise.resolve();
    expect(store.cotizacion()?.total).toBe(54085.5);
    expect(store.puedeConfirmar()).toBe(true);
  });

  it('loads catalogs and records API errors', async () => {
    const pending = store.loadCatalogos();
    httpMock.expectOne('/api/ciudades').flush([{ codigo: '11001', nombre: 'Bogotá', departamento: 'Cundinamarca' }]);
    httpMock.expectOne('/api/parametros').flush({
      tarifaBase: 45000, pesoBaseKg: 5, valorKgAdicional: 2000, iva: 0.19, topeValorDeclarado: 1500000, topeVolumenM3: 1.2, rangos: [],
    });
    await pending;
    expect(store.ciudades()[0].nombre).toBe('Bogotá');

    const failed = store.loadCatalogos();
    httpMock.expectOne('/api/ciudades').flush('x', { status: 500, statusText: 'err' });
    httpMock.expectOne('/api/parametros').flush('x', { status: 500, statusText: 'err' });
    await failed;
    expect(store.error()).toBeTruthy();
  });

  it('keeps confirm blocked and lists why a 7-digit destination phone is invalid', () => {
    fillValidForm(store);
    store.patchParte('destinatario', { telefono: '4331304' });
    expect(store.formularioValido()).toBe(false);
    expect(store.puedeConfirmar()).toBe(false);
    expect(store.mostrarErrores()).toBe(true);
    expect(store.errores().destinatario.telefono).toBe('El teléfono debe tener exactamente 10 dígitos.');
    expect(store.mensajesValidacion()).toContain('Destinatario: El teléfono debe tener exactamente 10 dígitos.');
  });

  it('lists missing document fields when the rest of the form is filled', () => {
    fillValidForm(store);
    store.patchParte('remitente', { tipoDocumento: '', numeroDocumento: '' });
    store.patchParte('destinatario', { tipoDocumento: '', numeroDocumento: '', telefono: '4331304' });
    expect(store.formularioValido()).toBe(false);
    expect(store.mensajesValidacion()).toContain('Remitente: Seleccione el tipo de documento.');
    expect(store.mensajesValidacion()).toContain('Destinatario: El teléfono debe tener exactamente 10 dígitos.');
    expect(store.mostrarErrores()).toBe(true);
  });

  it('hides validation messages until the operator starts filling the form', () => {
    expect(store.formularioIniciado()).toBe(false);
    expect(store.mostrarErrores()).toBe(false);
    store.patchParte('remitente', { segundoNombre: 'Edison' });
    expect(store.formularioIniciado()).toBe(true);
    expect(store.mostrarErrores()).toBe(true);
    store.patchParte('remitente', { segundoNombre: 'Edi3' });
    expect(store.errores().remitente.segundoNombre).toBe('El segundo nombre solo admite letras, tildes y ñ.');
  });
});
