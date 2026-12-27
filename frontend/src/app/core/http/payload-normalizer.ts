import { LoginResult } from '../../domain/models/auth.model';
import { Ciudad } from '../../domain/models/ciudad.model';
import { CotizacionResult } from '../../domain/models/cotizacion.model';
import { ParametrosNegocio, RangoValorDeclarado } from '../../domain/models/parametros.model';
import { emptyParte, ParteEnvio, TipoDocumento } from '../../domain/models/parte.model';
import { VentaConfirmada, VentaListItem, VentasPage } from '../../domain/models/venta.model';

function asRecord(value: unknown): Record<string, unknown> {
  return value !== null && typeof value === 'object' ? (value as Record<string, unknown>) : {};
}

function readString(source: Record<string, unknown>, keys: string[], fallback = ''): string {
  for (const key of keys) {
    const value = source[key];
    if (typeof value === 'string' && value.length > 0) {
      return value;
    }
    if (typeof value === 'number') {
      return String(value);
    }
  }
  return fallback;
}

function readNumber(source: Record<string, unknown>, keys: string[], fallback = 0): number {
  for (const key of keys) {
    const value = source[key];
    if (typeof value === 'number' && Number.isFinite(value)) {
      return value;
    }
    if (typeof value === 'string' && value.trim() !== '' && Number.isFinite(Number(value))) {
      return Number(value);
    }
  }
  return fallback;
}

function readParte(value: unknown): ParteEnvio {
  const source = asRecord(value);
  const tipo = readString(source, ['tipoDocumento', 'TipoDocumento']) as TipoDocumento | '';
  return {
    ...emptyParte(),
    tipoDocumento: tipo,
    numeroDocumento: readString(source, ['numeroDocumento', 'NumeroDocumento']),
    primerNombre: readString(source, ['primerNombre', 'PrimerNombre']),
    segundoNombre: readString(source, ['segundoNombre', 'SegundoNombre']),
    primerApellido: readString(source, ['primerApellido', 'PrimerApellido']),
    segundoApellido: readString(source, ['segundoApellido', 'SegundoApellido']),
    direccion: readString(source, ['direccion', 'Direccion']),
    telefono: readString(source, ['telefono', 'Telefono']),
  };
}

export function normalizeLoginResult(data: unknown): LoginResult {
  const source = asRecord(data);
  return {
    accessToken: readString(source, ['accessToken', 'AccessToken', 'token', 'Token', 'jwt', 'Jwt']),
    userName: readString(source, ['userName', 'UserName', 'usuario', 'Usuario']),
    expiresInSeconds: readNumber(source, ['expiresInSeconds', 'ExpiresInSeconds', 'expiresIn', 'ExpiresIn'], 900),
  };
}

export function normalizeCiudades(data: unknown): Ciudad[] {
  const list = Array.isArray(data) ? data : Array.isArray(asRecord(data)['items']) ? (asRecord(data)['items'] as unknown[]) : [];
  return list.map((item) => {
    const source = asRecord(item);
    return {
      codigo: readString(source, ['codigo', 'Codigo', 'code', 'Code']),
      nombre: readString(source, ['nombre', 'Nombre', 'name', 'Name']),
      departamento: readString(source, ['departamento', 'Departamento']),
    };
  });
}

function normalizeRango(item: unknown): RangoValorDeclarado {
  const source = asRecord(item);
  return {
    minExclusive: readNumber(source, ['minExclusive', 'MinExclusive', 'desde', 'Desde']),
    maxInclusive: readNumber(source, ['maxInclusive', 'MaxInclusive', 'hasta', 'Hasta']),
    rate: readNumber(source, ['rate', 'Rate', 'porcentaje', 'Porcentaje']),
  };
}

function catalogValue(parametros: unknown, keys: string[]): number | null {
  if (!Array.isArray(parametros)) {
    return null;
  }
  for (const item of parametros) {
    const source = asRecord(item);
    const clave = readString(source, ['clave', 'Clave']);
    if (keys.some((key) => key.toLowerCase() === clave.toLowerCase())) {
      return readNumber(source, ['valor', 'Valor']);
    }
  }
  return null;
}

export function normalizeParametros(data: unknown): ParametrosNegocio {
  const source = asRecord(data);
  const catalog = source['parametros'] ?? source['Parametros'];
  const rangosRaw = source['rangos'] ?? source['Rangos'] ?? source['rangosValorDeclarado'] ?? [];
  const rangos = Array.isArray(rangosRaw) ? rangosRaw.map(normalizeRango) : [];
  return {
    tarifaBase: catalogValue(catalog, ['TarifaBase']) ?? readNumber(source, ['tarifaBase', 'TarifaBase']),
    pesoBaseKg: catalogValue(catalog, ['PesoBaseKg']) ?? readNumber(source, ['pesoBaseKg', 'PesoBaseKg', 'pesoBase', 'PesoBase']),
    valorKgAdicional: catalogValue(catalog, ['ValorKgAdicional']) ?? readNumber(source, ['valorKgAdicional', 'ValorKgAdicional']),
    iva: catalogValue(catalog, ['IvaTasa']) ?? readNumber(source, ['iva', 'Iva', 'tasaIva', 'TasaIva', 'ivaTasa', 'IvaTasa']),
    topeValorDeclarado:
      catalogValue(catalog, ['TopeValorDeclarado']) ?? readNumber(source, ['topeValorDeclarado', 'TopeValorDeclarado']),
    topeVolumenM3:
      catalogValue(catalog, ['TopeVolumenM3']) ?? readNumber(source, ['topeVolumenM3', 'TopeVolumenM3', 'topeVolumen', 'TopeVolumen']),
    rangos,
  };
}

export function normalizeCotizacion(data: unknown): CotizacionResult {
  const source = asRecord(data);
  return {
    volumenM3: readNumber(source, ['volumenM3', 'VolumenM3', 'volumen', 'Volumen']),
    valorBruto: readNumber(source, ['valorBruto', 'ValorBruto']),
    porcentajeDeclarado: readNumber(source, ['porcentajeDeclarado', 'PorcentajeDeclarado']),
    cargoDeclarado: readNumber(source, ['cargoDeclarado', 'CargoDeclarado']),
    subtotal: readNumber(source, ['subtotal', 'Subtotal']),
    iva: readNumber(source, ['iva', 'Iva']),
    total: readNumber(source, ['total', 'Total']),
  };
}

export function normalizeVenta(data: unknown): VentaConfirmada {
  const source = asRecord(data);
  const cotizacion = normalizeCotizacion(source['liquidacion'] ?? source['Liquidacion'] ?? source);
  return {
    ...cotizacion,
    id: readString(source, ['id', 'Id']),
    numeroRemesa: readNumber(source, ['numeroRemesa', 'NumeroRemesa', 'remittanceNumber', 'RemittanceNumber', 'remesa', 'Remesa']),
    soldAtUtc: readString(source, ['soldAtUtc', 'SoldAtUtc', 'fechaUtc', 'FechaUtc']),
    origenCiudadCodigo: readString(source, ['origenCiudadCodigo', 'OrigenCiudadCodigo']),
    destinoCiudadCodigo: readString(source, ['destinoCiudadCodigo', 'DestinoCiudadCodigo']),
    origenCiudadNombre: readString(source, ['origenCiudadNombre', 'OrigenCiudadNombre', 'origen', 'Origen']),
    destinoCiudadNombre: readString(source, ['destinoCiudadNombre', 'DestinoCiudadNombre', 'destino', 'Destino']),
    remitente: readParte(source['remitente'] ?? source['Remitente']),
    destinatario: readParte(source['destinatario'] ?? source['Destinatario']),
    largoM: readNumber(source, ['largoM', 'LargoM']),
    anchoM: readNumber(source, ['anchoM', 'AnchoM']),
    altoM: readNumber(source, ['altoM', 'AltoM']),
    pesoKg: readNumber(source, ['pesoKg', 'PesoKg', 'peso', 'Peso']),
    valorDeclarado: readNumber(source, ['valorDeclarado', 'ValorDeclarado']),
  };
}

export function normalizeVentaListItem(item: unknown): VentaListItem {
  const source = asRecord(item);
  return {
    id: readString(source, ['id', 'Id']),
    numeroRemesa: readNumber(source, ['numeroRemesa', 'NumeroRemesa', 'remittanceNumber', 'RemittanceNumber', 'remesa', 'Remesa']),
    origen: readString(source, ['origen', 'Origen', 'origenCiudadNombre', 'OrigenCiudadNombre']),
    destino: readString(source, ['destino', 'Destino', 'destinoCiudadNombre', 'DestinoCiudadNombre']),
    pesoKg: readNumber(source, ['pesoKg', 'PesoKg', 'peso', 'Peso']),
    valorDeclarado: readNumber(source, ['valorDeclarado', 'ValorDeclarado']),
    soldAtUtc: readString(source, ['soldAtUtc', 'SoldAtUtc', 'fechaUtc', 'FechaUtc', 'fecha', 'Fecha']),
    total: readNumber(source, ['total', 'Total']),
  };
}

export function normalizeVentasPage(data: unknown, page: number, pageSize: number): VentasPage {
  if (Array.isArray(data)) {
    return {
      items: data.map(normalizeVentaListItem),
      totalCount: data.length,
      page,
      pageSize,
    };
  }
  const source = asRecord(data);
  const rawItems = source['items'] ?? source['Items'] ?? source['ventas'] ?? source['Ventas'] ?? [];
  const items = Array.isArray(rawItems) ? rawItems.map(normalizeVentaListItem) : [];
  return {
    items,
    totalCount: readNumber(source, ['totalCount', 'TotalCount', 'total', 'Total'], items.length),
    page: readNumber(source, ['page', 'Page'], page),
    pageSize: readNumber(source, ['pageSize', 'PageSize'], pageSize),
  };
}
