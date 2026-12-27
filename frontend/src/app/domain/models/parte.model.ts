export type TipoDocumento = 'CC' | 'CE' | 'NIT' | 'Pasaporte';

export const TIPOS_DOCUMENTO: readonly TipoDocumento[] = ['CC', 'CE', 'NIT', 'Pasaporte'];

export interface ParteEnvio {
  tipoDocumento: TipoDocumento | '';
  numeroDocumento: string;
  primerNombre: string;
  segundoNombre: string;
  primerApellido: string;
  segundoApellido: string;
  direccion: string;
  telefono: string;
}

export function emptyParte(): ParteEnvio {
  return {
    tipoDocumento: '',
    numeroDocumento: '',
    primerNombre: '',
    segundoNombre: '',
    primerApellido: '',
    segundoApellido: '',
    direccion: '',
    telefono: '',
  };
}
