import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { map, Observable } from 'rxjs';
import { Ciudad } from '../../domain/models/ciudad.model';
import { ParametrosNegocio } from '../../domain/models/parametros.model';
import { apiUrl } from '../http/api-url';
import { normalizeCiudades, normalizeParametros } from '../http/payload-normalizer';

@Service()
export class CatalogoApi {
  private readonly http = inject(HttpClient);

  getCiudades(): Observable<Ciudad[]> {
    return this.http.get<unknown>(apiUrl('/api/ciudades')).pipe(map((data) => normalizeCiudades(data)));
  }

  getParametros(): Observable<ParametrosNegocio> {
    return this.http.get<unknown>(apiUrl('/api/parametros')).pipe(map((data) => normalizeParametros(data)));
  }
}
