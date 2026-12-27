import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { VentaConfirmada } from '../../../domain/models/venta.model';
import { BogotaFechaPipe } from '../../../shared/pipes/bogota-fecha-pipe';
import { VentasApi } from '../../reporte/ventas-api';
import { Impresion } from '../impresion';

@Component({
  selector: 'app-documento-impresion',
  imports: [CurrencyPipe, DecimalPipe, RouterLink, BogotaFechaPipe],
  templateUrl: './documento-impresion.html',
  styleUrl: './documento-impresion.scss',
})
export class DocumentoImpresion implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly ventasApi = inject(VentasApi);
  private readonly impresion = inject(Impresion);

  protected readonly venta = signal<VentaConfirmada | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly tipo = signal<'guia' | 'factura'>('guia');
  protected readonly esFactura = computed(() => this.tipo() === 'factura');

  ngOnInit(): void {
    const tipo = this.route.snapshot.paramMap.get('tipo') === 'factura' ? 'factura' : 'guia';
    const id = this.route.snapshot.paramMap.get('id') ?? '';
    this.tipo.set(tipo);
    void this.cargar(id);
  }

  imprimir(): void {
    this.impresion.print();
  }

  nombreCompleto(parte: VentaConfirmada['remitente']): string {
    return [parte.primerNombre, parte.segundoNombre, parte.primerApellido, parte.segundoApellido]
      .filter((item) => item.trim() !== '')
      .join(' ');
  }

  private async cargar(id: string): Promise<void> {
    try {
      const venta = await firstValueFrom(this.ventasApi.getById(id));
      this.venta.set(venta);
    } catch (error) {
      this.error.set(error instanceof Error ? error.message : 'No fue posible cargar la venta persistida.');
    }
  }
}
