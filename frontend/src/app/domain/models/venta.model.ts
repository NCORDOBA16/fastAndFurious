import { CotizacionRequest, CotizacionResult } from './cotizacion.model';
import { ParteEnvio } from './parte.model';

export interface VentaConfirmada extends CotizacionResult {
  id: string;
  numeroRemesa: number;
  soldAtUtc: string;
  origenCiudadCodigo: string;
  destinoCiudadCodigo: string;
  origenCiudadNombre: string;
  destinoCiudadNombre: string;
  remitente: ParteEnvio;
  destinatario: ParteEnvio;
  largoM: number;
  anchoM: number;
  altoM: number;
  pesoKg: number;
  valorDeclarado: number;
}

export interface VentaListItem {
  id: string;
  numeroRemesa: number;
  origen: string;
  destino: string;
  pesoKg: number;
  valorDeclarado: number;
  soldAtUtc: string;
  total: number;
}

export interface VentasPage {
  items: VentaListItem[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export type VentaRequest = CotizacionRequest;
