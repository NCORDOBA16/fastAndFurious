import { Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { HealthMonitor } from './core/health/health-monitor';
import { HealthUnavailable } from './shared/health/health-unavailable/health-unavailable';

@Component({
  imports: [RouterOutlet, HealthUnavailable],
  selector: 'app-root',
  styleUrl: './app.scss',
  templateUrl: './app.html',
})
export class App {
  protected readonly monitor = inject(HealthMonitor);
}
