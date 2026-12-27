import { normalizeLoginResult, normalizeParametros, normalizeVentasPage } from './payload-normalizer';

describe('payload-normalizer', () => {
  it('reads login tokens from camelCase or PascalCase payloads', () => {
    expect(normalizeLoginResult({ AccessToken: 'xyz', UserName: 'ana' }).accessToken).toBe('xyz');
    expect(normalizeLoginResult({ accessToken: 'abc', userName: 'ana' }).userName).toBe('ana');
  });

  it('maps business parameters from the API without local tariff constants', () => {
    const parametros = normalizeParametros({
      tarifaBase: 45000,
      pesoBaseKg: 5,
      valorKgAdicional: 2000,
      iva: 0.19,
      topeValorDeclarado: 1500000,
      topeVolumenM3: 1.2,
      rangos: [{ maxInclusive: 100000, rate: 0.01 }],
    });
    expect(parametros.topeVolumenM3).toBe(1.2);
    expect(parametros.rangos[0].rate).toBe(0.01);
  });

  it('maps the catalog payload returned by GET /api/parametros', () => {
    const parametros = normalizeParametros({
      parametros: [
        { clave: 'TarifaBase', valor: 45000 },
        { clave: 'PesoBaseKg', valor: 5 },
        { clave: 'ValorKgAdicional', valor: 2000 },
        { clave: 'IvaTasa', valor: 0.19 },
        { clave: 'TopeValorDeclarado', valor: 1500000 },
        { clave: 'TopeVolumenM3', valor: 1.2 },
      ],
      rangos: [{ minExclusive: 0, maxInclusive: 100000, rate: 0.01 }],
    });
    expect(parametros.tarifaBase).toBe(45000);
    expect(parametros.iva).toBe(0.19);
    expect(parametros.topeVolumenM3).toBe(1.2);
    expect(parametros.rangos[0].rate).toBe(0.01);
  });

  it('normalizes a paged sales payload', () => {
    const page = normalizeVentasPage(
      { items: [{ id: '1', numeroRemesa: 1000001, origen: 'Cali', destino: 'Pasto', pesoKg: 2, valorDeclarado: 10, soldAtUtc: '2026-01-01T00:00:00Z', total: 1 }], totalCount: 1 },
      1,
      10,
    );
    expect(page.items[0].numeroRemesa).toBe(1000001);
    expect(page.totalCount).toBe(1);
  });
});
