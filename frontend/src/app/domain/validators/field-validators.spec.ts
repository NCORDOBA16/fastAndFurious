import {
  filterAddressInput,
  filterDecimalInput,
  filterDocumentInput,
  filterIntegerInput,
  filterNameInput,
  filterPhoneInput,
  isValidAddress,
  isValidDeclaredValue,
  isValidDocument,
  isValidName,
  isValidPhone,
  isValidPositiveDecimal,
  mensajeDecimalPositivo,
  mensajeDireccion,
  mensajeDocumento,
  mensajeNombre,
  mensajeTelefono,
  mensajeTipoDocumento,
  mensajeValorDeclarado,
  volumeM3,
} from './field-validators';

describe('field-validators', () => {
  it('accepts CC between 6 and 10 digits and rejects letters', () => {
    expect(isValidDocument('CC', '123456')).toBe(true);
    expect(isValidDocument('CC', '1234567890')).toBe(true);
    expect(isValidDocument('CC', '12345')).toBe(false);
    expect(isValidDocument('CC', '12345678901')).toBe(false);
    expect(isValidDocument('CC', 'ABC123')).toBe(false);
  });

  it('accepts CE and passport alphanumeric 6-12', () => {
    expect(isValidDocument('CE', 'AB1234')).toBe(true);
    expect(isValidDocument('Pasaporte', 'PASA12345678')).toBe(true);
    expect(isValidDocument('CE', 'AB12')).toBe(false);
    expect(isValidDocument('Pasaporte', 'TOO-LONG-VALUE')).toBe(false);
  });

  it('accepts NIT 9-10 digits with optional DV', () => {
    expect(isValidDocument('NIT', '900123456')).toBe(true);
    expect(isValidDocument('NIT', '9001234567')).toBe(true);
    expect(isValidDocument('NIT', '900123456-1')).toBe(true);
    expect(isValidDocument('NIT', '90012')).toBe(false);
    expect(isValidDocument('', '123456')).toBe(false);
  });

  it('requires names with letters, tildes and ñ only', () => {
    expect(isValidName('María', true)).toBe(true);
    expect(isValidName('Muñoz', true)).toBe(true);
    expect(isValidName('', false)).toBe(true);
    expect(isValidName('', true)).toBe(false);
    expect(isValidName('Juan3', true)).toBe(false);
  });

  it('validates address charset, phone and package numbers', () => {
    expect(isValidAddress('Calle 10 # 5-20, Apto. 301')).toBe(true);
    expect(isValidAddress('Calle 10 @ casa')).toBe(false);
    expect(isValidPhone('3001234567')).toBe(true);
    expect(isValidPhone('300123456')).toBe(false);
    expect(isValidPositiveDecimal(0.125, 3)).toBe(true);
    expect(isValidPositiveDecimal(0.1256, 3)).toBe(false);
    expect(isValidPositiveDecimal(0, 3)).toBe(false);
    expect(isValidDeclaredValue(1500000)).toBe(true);
    expect(isValidDeclaredValue(10.5)).toBe(false);
    expect(volumeM3(1, 1, 1.2)).toBeCloseTo(1.2);
  });

  it('filters keyboard input by field rules', () => {
    expect(filterNameInput('Ana3 María!')).toBe('AnaMaría');
    expect(filterAddressInput('Cra 7 # 12-3 @x')).toBe('Cra 7 # 12-3 x');
    expect(filterPhoneInput('30a012345678')).toBe('3001234567');
    expect(filterDocumentInput('CC', '12ab34567890')).toBe('1234567890');
    expect(filterDocumentInput('NIT', '900.123.456-1')).toBe('900123456-1');
    expect(filterIntegerInput('1.500.000')).toBe('1500000');
    expect(filterDecimalInput('1.23456', 3)).toBe('1.234');
    expect(filterDecimalInput('0,4', 3)).toBe('0.4');
    expect(filterDecimalInput('0,40', 3)).toBe('0.40');
    expect(filterDecimalInput('4,5', 3)).toBe('4.5');
  });

  it('explains document, phone and package validation failures', () => {
    expect(mensajeTipoDocumento('')).toBe('Seleccione el tipo de documento.');
    expect(mensajeTipoDocumento('CC')).toBeNull();
    expect(mensajeDocumento('', '123456')).toBe('Seleccione primero el tipo de documento.');
    expect(mensajeDocumento('CC', '')).toBe('El número de documento es obligatorio.');
    expect(mensajeDocumento('CC', '123')).toBe('El número de documento no cumple el formato del tipo indicado.');
    expect(mensajeDocumento('CC', '123456')).toBeNull();
    expect(mensajeNombre('', true, 'El primer nombre')).toBe('El primer nombre es obligatorio.');
    expect(mensajeNombre('', false, 'El segundo nombre')).toBeNull();
    expect(mensajeNombre('Juan3', true, 'El primer nombre')).toBe('El primer nombre solo admite letras, tildes y ñ.');
    expect(mensajeNombre('Juan', true, 'El primer nombre')).toBeNull();
    expect(mensajeDireccion('')).toBe('La dirección es obligatoria.');
    expect(mensajeDireccion('Calle 10 @ casa')).toBe('La dirección solo admite letras, números, espacio, #, -, . y ,.');
    expect(mensajeDireccion('cra 99 #69a-81')).toBeNull();
    expect(mensajeTelefono('')).toBe('El teléfono es obligatorio.');
    expect(mensajeTelefono('4331304')).toBe('El teléfono debe tener exactamente 10 dígitos.');
    expect(mensajeTelefono('3168786031')).toBeNull();
    expect(mensajeDecimalPositivo(0, 3, 'El largo')).toBe('El largo debe ser mayor que 0.');
    expect(mensajeDecimalPositivo(0.1256, 3, 'El largo')).toBe('El largo admite hasta 3 decimales.');
    expect(mensajeDecimalPositivo(4, null, 'El peso')).toBeNull();
    expect(mensajeValorDeclarado(0)).toBe('El valor declarado debe ser un entero COP mayor que 0.');
    expect(mensajeValorDeclarado(80000)).toBeNull();
  });
});
