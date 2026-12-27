import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { map, Observable } from 'rxjs';
import { CotizacionRequest, CotizacionResult } from '../../domain/models/cotizacion.model';
import { VentaConfirmada } from '../../domain/models/venta.model';
import { apiUrl } from '../../core/http/api-url';
import { normalizeCotizacion, normalizeVenta } from '../../core/http/payload-normalizer';

export function toApiShipmentBody(request: CotizacionRequest): Record<string, unknown> {
  return {
    origenCiudadCodigo: request.origenCiudadCodigo,
    destinoCiudadCodigo: request.destinoCiudadCodigo,
    remitente: request.remitente,
    destinatario: request.destinatario,
    paquete: {
      largoM: request.largoM,
      anchoM: request.anchoM,
      altoM: request.altoM,
      pesoKg: request.pesoKg,
      valorDeclarado: request.valorDeclarado,
    },
  };
}

@Service()
export class CotizacionApi {
  private readonly http = inject(HttpClient);

  cotizar(request: CotizacionRequest): Observable<CotizacionResult> {
    return this.http
      .post<unknown>(apiUrl('/api/cotizaciones'), toApiShipmentBody(request))
      .pipe(map((data) => normalizeCotizacion(data)));
  }

  confirmarVenta(request: CotizacionRequest): Observable<VentaConfirmada> {
    return this.http
      .post<unknown>(apiUrl('/api/ventas'), toApiShipmentBody(request))
      .pipe(map((data) => normalizeVenta(data)));
  }
}
