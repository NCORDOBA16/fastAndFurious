import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { map, Observable } from 'rxjs';
import { apiUrl } from '../../core/http/api-url';
import { normalizeVenta, normalizeVentasPage } from '../../core/http/payload-normalizer';
import { VentaConfirmada, VentasPage } from '../../domain/models/venta.model';

@Service()
export class VentasApi {
  private readonly http = inject(HttpClient);

  list(page: number, pageSize: number, remesa: string): Observable<VentasPage> {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (remesa.trim() !== '') {
      params = params.set('remesa', remesa.trim());
    }
    return this.http
      .get<unknown>(apiUrl('/api/ventas'), { params })
      .pipe(map((data) => normalizeVentasPage(data, page, pageSize)));
  }

  getById(id: string): Observable<VentaConfirmada> {
    return this.http.get<unknown>(apiUrl(`/api/ventas/${id}`)).pipe(map((data) => normalizeVenta(data)));
  }
}
