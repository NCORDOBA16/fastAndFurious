import { Component, inject, signal } from '@angular/core';
import { FormField, form, required, submit } from '@angular/forms/signals';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthSession } from '../../../core/auth/auth-session';
import { ApiClientError, isUserBlockedPayload } from '../../../domain/models/api-response.model';

@Component({
  selector: 'app-login',
  imports: [FormField],
  templateUrl: './login.html',
  styleUrl: './login.scss',
})
export class Login {
  private readonly session = inject(AuthSession);
  private readonly router = inject(Router);

  protected readonly model = signal({
    userName: '',
    password: '',
  });
  protected readonly loginForm = form(this.model, (path) => {
    required(path.userName, { message: 'El usuario es obligatorio.' });
    required(path.password, { message: 'La contraseña es obligatoria.' });
  });
  protected readonly error = signal<string | null>(null);
  protected readonly enviando = signal(false);

  async onSubmit(): Promise<void> {
    this.error.set(null);
    await submit(this.loginForm, async () => {
      this.enviando.set(true);
      try {
        await firstValueFrom(
          this.session.login({
            userName: this.model().userName.trim(),
            password: this.model().password,
          }),
        );
        await this.router.navigate(['/admision'], { queryParamsHandling: 'preserve' });
      } catch (error) {
        if (error instanceof ApiClientError && error.httpCode === 403 && isUserBlockedPayload(error.errors, error.message)) {
          await this.session.goToBlocked();
          return;
        }
        this.error.set(error instanceof Error ? error.message : 'No fue posible iniciar sesión.');
      } finally {
        this.enviando.set(false);
      }
    });
  }
}
