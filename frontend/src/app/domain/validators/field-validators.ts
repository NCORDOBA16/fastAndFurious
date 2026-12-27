import { TipoDocumento } from '../models/parte.model';

const NAME_PATTERN = /^[A-Za-zÁÉÍÓÚÜÑáéíóúüñ]+$/;
const ADDRESS_PATTERN = /^[A-Za-zÁÉÍÓÚÜÑáéíóúüñ0-9 #.,\-]+$/;
const PHONE_PATTERN = /^\d{10}$/;
const CC_PATTERN = /^\d{6,10}$/;
const ALPHANUM_6_12 = /^[A-Za-z0-9]{6,12}$/;
const NIT_PATTERN = /^\d{9,10}(-\d)?$/;

export function isBlank(value: string | null | undefined): boolean {
  return value === null || value === undefined || value.trim() === '';
}

export function isValidName(value: string, required: boolean): boolean {
  if (isBlank(value)) {
    return !required;
  }
  return NAME_PATTERN.test(value.trim());
}

export function isValidAddress(value: string): boolean {
  return !isBlank(value) && ADDRESS_PATTERN.test(value.trim());
}

export function isValidPhone(value: string): boolean {
  return PHONE_PATTERN.test(value.trim());
}

export function isValidDocument(tipo: TipoDocumento | '', numero: string): boolean {
  const value = numero.trim();
  if (!tipo || isBlank(value)) {
    return false;
  }
  switch (tipo) {
    case 'CC':
      return CC_PATTERN.test(value);
    case 'CE':
    case 'Pasaporte':
      return ALPHANUM_6_12.test(value);
    case 'NIT':
      return NIT_PATTERN.test(value);
    default:
      return false;
  }
}

export function mensajeTipoDocumento(tipo: TipoDocumento | ''): string | null {
  return tipo ? null : 'Seleccione el tipo de documento.';
}

export function mensajeDocumento(tipo: TipoDocumento | '', numero: string): string | null {
  if (!tipo) {
    return 'Seleccione primero el tipo de documento.';
  }
  if (isBlank(numero)) {
    return 'El número de documento es obligatorio.';
  }
  if (!isValidDocument(tipo, numero)) {
    return 'El número de documento no cumple el formato del tipo indicado.';
  }
  return null;
}

export function mensajeNombre(value: string, required: boolean, etiqueta: string): string | null {
  if (isBlank(value)) {
    return required ? `${etiqueta} es obligatorio.` : null;
  }
  return isValidName(value, required) ? null : `${etiqueta} solo admite letras, tildes y ñ.`;
}

export function mensajeDireccion(value: string): string | null {
  if (isBlank(value)) {
    return 'La dirección es obligatoria.';
  }
  return isValidAddress(value) ? null : 'La dirección solo admite letras, números, espacio, #, -, . y ,.';
}

export function mensajeTelefono(value: string): string | null {
  if (isBlank(value)) {
    return 'El teléfono es obligatorio.';
  }
  return isValidPhone(value) ? null : 'El teléfono debe tener exactamente 10 dígitos.';
}

export function mensajeDecimalPositivo(value: number, maxDecimals: number | null, etiqueta: string): string | null {
  if (!Number.isFinite(value) || value <= 0) {
    return `${etiqueta} debe ser mayor que 0.`;
  }
  if (maxDecimals !== null && countDecimals(value) > maxDecimals) {
    return `${etiqueta} admite hasta ${maxDecimals} decimales.`;
  }
  return null;
}

export function mensajeValorDeclarado(value: number): string | null {
  return isValidDeclaredValue(value) ? null : 'El valor declarado debe ser un entero COP mayor que 0.';
}

export function countDecimals(value: number): number {
  const text = value.toString();
  const index = text.indexOf('.');
  return index === -1 ? 0 : text.length - index - 1;
}

export function isValidPositiveDecimal(value: number, maxDecimals: number | null): boolean {
  if (!Number.isFinite(value) || value <= 0) {
    return false;
  }
  if (maxDecimals === null) {
    return true;
  }
  return countDecimals(value) <= maxDecimals;
}

export function isValidDeclaredValue(value: number): boolean {
  return Number.isInteger(value) && value > 0;
}

export function volumeM3(largoM: number, anchoM: number, altoM: number): number {
  return largoM * anchoM * altoM;
}

export function filterNameInput(value: string): string {
  return value.replace(/[^A-Za-zÁÉÍÓÚÜÑáéíóúüñ]/g, '');
}

export function filterAddressInput(value: string): string {
  return value.replace(/[^A-Za-zÁÉÍÓÚÜÑáéíóúüñ0-9 #.,\-]/g, '');
}

export function filterPhoneInput(value: string): string {
  return value.replace(/\D/g, '').slice(0, 10);
}

export function filterDocumentInput(tipo: TipoDocumento | '', value: string): string {
  if (tipo === 'CC') {
    return value.replace(/\D/g, '').slice(0, 10);
  }
  if (tipo === 'NIT') {
    return value.replace(/[^\d-]/g, '').slice(0, 12);
  }
  return value.replace(/[^A-Za-z0-9]/g, '').slice(0, 12);
}

export function filterIntegerInput(value: string): string {
  return value.replace(/\D/g, '');
}

export function filterDecimalInput(value: string, maxDecimals: number): string {
  // es-CO keyboards type decimals with comma; the store and API expect a dot.
  const cleaned = value.replace(/,/g, '.').replace(/[^0-9.]/g, '');
  const [integerPart, ...rest] = cleaned.split('.');
  if (rest.length === 0) {
    return integerPart;
  }
  return `${integerPart}.${rest.join('').slice(0, maxDecimals)}`;
}
