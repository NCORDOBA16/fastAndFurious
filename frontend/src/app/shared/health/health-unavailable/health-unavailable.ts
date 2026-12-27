import { Component, computed, inject } from '@angular/core';
import { HealthMonitor } from '../../../core/health/health-monitor';

@Component({
  selector: 'app-health-unavailable',
  templateUrl: './health-unavailable.html',
  styleUrl: './health-unavailable.scss',
})
export class HealthUnavailable {
  private readonly monitor = inject(HealthMonitor);

  protected readonly summary = this.monitor.summary;
  protected readonly backendLabel = computed(() =>
    this.monitor.backendAvailable() ? 'Disponible' : 'No disponible',
  );
  protected readonly databaseLabel = computed(() => {
    const status = this.monitor.databaseStatus();
    if (status === 'available') {
      return 'Disponible';
    }
    if (status === 'unavailable') {
      return 'No disponible';
    }
    return 'No verificada';
  });
  protected readonly checking = this.monitor.checking;

  retry(): void {
    void this.monitor.check();
  }
}
