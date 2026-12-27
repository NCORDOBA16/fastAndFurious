import { ParteEnvio } from './parte.model';

export interface CotizacionRequest {
  origenCiudadCodigo: string;
  destinoCiudadCodigo: string;
  remitente: ParteEnvio;
  destinatario: ParteEnvio;
  largoM: number;
  anchoM: number;
  altoM: number;
  pesoKg: number;
  valorDeclarado: number;
}

export interface CotizacionResult {
  volumenM3: number;
  valorBruto: number;
  porcentajeDeclarado: number;
  cargoDeclarado: number;
  subtotal: number;
  iva: number;
  total: number;
}
