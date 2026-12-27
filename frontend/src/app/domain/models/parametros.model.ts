export interface RangoValorDeclarado {
  minExclusive: number;
  maxInclusive: number;
  rate: number;
}

export interface ParametrosNegocio {
  tarifaBase: number;
  pesoBaseKg: number;
  valorKgAdicional: number;
  iva: number;
  topeValorDeclarado: number;
  topeVolumenM3: number;
  rangos: RangoValorDeclarado[];
}
