import { Component, computed, inject } from '@angular/core';
import { HealthMonitor } from '../../../core/health/health-monitor';

@Component({
  selector: 'app-health-status',
  templateUrl: './health-status.html',
  styleUrl: './health-status.scss',
})
export class HealthStatus {
  private readonly monitor = inject(HealthMonitor);

  protected readonly visible = computed(() => this.monitor.healthy());
  protected readonly label = computed(() =>
    this.monitor.healthy() ? 'Backend activo' : 'Backend no disponible',
  );
}
