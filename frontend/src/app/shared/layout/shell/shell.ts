import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthSession } from '../../../core/auth/auth-session';
import { AuthStore } from '../../../core/auth/auth-store';
import { HealthStatus } from '../../health/health-status/health-status';

@Component({
  selector: 'app-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, HealthStatus],
  templateUrl: './shell.html',
  styleUrl: './shell.scss',
})
export class Shell {
  private readonly session = inject(AuthSession);
  private readonly router = inject(Router);
  protected readonly store = inject(AuthStore);

  async logout(): Promise<void> {
    try {
      await new Promise<void>((resolve, reject) => {
        this.session.logout().subscribe({ next: () => resolve(), error: (err: unknown) => reject(err) });
      });
    } catch {
      this.store.clearSession();
    }
    await this.router.navigate(['/login'], { queryParamsHandling: 'preserve' });
  }
}
