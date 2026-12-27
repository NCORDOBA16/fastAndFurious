import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { VentaListItem } from '../../../domain/models/venta.model';
import { BogotaFechaPipe } from '../../../shared/pipes/bogota-fecha-pipe';
import { VentasApi } from '../ventas-api';

@Component({
  selector: 'app-reporte',
  imports: [CurrencyPipe, DecimalPipe, RouterLink, BogotaFechaPipe],
  templateUrl: './reporte.html',
  styleUrl: './reporte.scss',
})
export class Reporte implements OnInit {
  private readonly ventasApi = inject(VentasApi);

  protected readonly items = signal<VentaListItem[]>([]);
  protected readonly page = signal(1);
  protected readonly pageSize = signal(10);
  protected readonly totalCount = signal(0);
  protected readonly remesa = signal('');
  protected readonly error = signal<string | null>(null);
  protected readonly cargando = signal(false);
  protected readonly totalPages = computed(() => Math.max(1, Math.ceil(this.totalCount() / this.pageSize())));

  ngOnInit(): void {
    void this.cargar();
  }

  async cargar(): Promise<void> {
    this.cargando.set(true);
    this.error.set(null);
    try {
      const result = await firstValueFrom(this.ventasApi.list(this.page(), this.pageSize(), this.remesa()));
      this.items.set(result.items);
      this.totalCount.set(result.totalCount);
    } catch (error) {
      this.error.set(error instanceof Error ? error.message : 'No fue posible consultar el reporte.');
    } finally {
      this.cargando.set(false);
    }
  }

  onFiltro(value: string): void {
    this.remesa.set(value.replace(/\D/g, ''));
  }

  async filtrar(): Promise<void> {
    this.page.set(1);
    await this.cargar();
  }

  async anterior(): Promise<void> {
    if (this.page() <= 1) {
      return;
    }
    this.page.update((value) => value - 1);
    await this.cargar();
  }

  async siguiente(): Promise<void> {
    if (this.page() >= this.totalPages()) {
      return;
    }
    this.page.update((value) => value + 1);
    await this.cargar();
  }
}
