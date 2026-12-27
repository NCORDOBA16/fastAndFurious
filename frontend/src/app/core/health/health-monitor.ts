import { computed, inject, Service, signal } from '@angular/core';
import { HealthSnapshot, INITIAL_HEALTH_SNAPSHOT } from '../../domain/models/health.model';
import { RuntimeConfig } from '../config/runtime-config';
import { HealthApi } from './health-api';
import { backendDownSnapshot, interpretLegacyReady, interpretLiveAndReady } from './health-payload';

@Service()
export class HealthMonitor {
  private readonly api = inject(HealthApi);
  private readonly runtime = inject(RuntimeConfig);
  private readonly snapshotSignal = signal<HealthSnapshot>(INITIAL_HEALTH_SNAPSHOT);
  private timer: ReturnType<typeof setInterval> | null = null;
  private inFlight: Promise<void> | null = null;

  readonly snapshot = this.snapshotSignal.asReadonly();
  readonly checked = computed(() => this.snapshotSignal().checked);
  readonly checking = computed(() => this.snapshotSignal().checking);
  readonly healthy = computed(() => this.snapshotSignal().healthy);
  readonly backendAvailable = computed(() => this.snapshotSignal().backendAvailable);
  readonly databaseAvailable = computed(() => this.snapshotSignal().databaseAvailable);
  readonly databaseStatus = computed(() => this.snapshotSignal().databaseStatus);
  readonly summary = computed(() => this.snapshotSignal().summary);

  async start(): Promise<void> {
    await this.check();
    this.schedule();
  }

  check(): Promise<void> {
    if (this.inFlight) {
      return this.inFlight;
    }
    this.inFlight = this.runCheck().finally(() => {
      this.inFlight = null;
    });
    return this.inFlight;
  }

  stop(): void {
    if (this.timer !== null) {
      clearInterval(this.timer);
      this.timer = null;
    }
  }

  private schedule(): void {
    this.stop();
    const minutes = this.runtime.healthcheckIntervalMinutes();
    this.timer = setInterval(() => {
      void this.check();
    }, minutes * 60_000);
  }

  private async runCheck(): Promise<void> {
    this.snapshotSignal.update((current) => ({ ...current, checking: true }));
    const live = await this.api.probe('/health/live');
    if (live.status === 404) {
      const ready = await this.api.probe('/health/ready');
      if (ready.status === 404) {
        const combined = await this.api.probe('/health');
        this.snapshotSignal.set(interpretLegacyReady(combined));
        return;
      }
      this.snapshotSignal.set(interpretLegacyReady(ready));
      return;
    }
    if (!live.reachable || live.status === 0) {
      this.snapshotSignal.set(backendDownSnapshot());
      return;
    }
    const report = await this.api.probe('/health');
    if (report.status === 404) {
      const ready = await this.api.probe('/health/ready');
      this.snapshotSignal.set(interpretLiveAndReady(live, ready));
      return;
    }
    this.snapshotSignal.set(interpretLiveAndReady(live, report));
  }
}
