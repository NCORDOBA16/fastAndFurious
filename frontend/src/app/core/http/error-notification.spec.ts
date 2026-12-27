import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { ApiClientError } from '../../domain/models/api-response.model';
import { describeHttpError, ErrorNotification } from './error-notification';

const fire = vi.hoisted(() =>
  vi.fn<(options: Record<string, unknown>) => Promise<{ isConfirmed: boolean }>>(() =>
    Promise.resolve({ isConfirmed: true }),
  ),
);

vi.mock('sweetalert2', () => ({
  default: {
    fire,
  },
}));

describe('ErrorNotification', () => {
  beforeEach(() => {
    fire.mockClear();
    TestBed.configureTestingModule({});
  });

  it('builds Spanish alerts from the unwrapped response pattern', () => {
    const error = new ApiClientError('El valor declarado supera el tope.', 422, ['valorDeclarado']);
    expect(describeHttpError(error)).toEqual({
      title: 'Datos no válidos',
      text: 'El valor declarado supera el tope.\nvalorDeclarado',
    });
  });

  it('reads message and errors from an HTTP wrapper when unwrap did not run', () => {
    const error = new HttpErrorResponse({
      status: 400,
      statusText: 'Bad Request',
      error: { message: 'Ciudad inválida', errors: { destino: 'requerido' } },
    });
    expect(describeHttpError(error).title).toBe('Solicitud inválida');
    expect(describeHttpError(error).text).toContain('Ciudad inválida');
    expect(describeHttpError(error).text).toContain('destino: requerido');
  });

  it('describes network failures in Spanish', () => {
    expect(describeHttpError(new HttpErrorResponse({ status: 0, statusText: 'Unknown Error' })).title).toBe('Sin conexión');
    expect(describeHttpError(new Error('fallo interno')).text).toBe('fallo interno');
    expect(describeHttpError('x').text).toBe('La solicitud no se pudo completar.');
    expect(describeHttpError(new ApiClientError('', 500, { codigo: 'E1' })).text).toContain('codigo');
    expect(describeHttpError(new ApiClientError('mismo', 404, 'mismo')).text).toBe('mismo');
    expect(describeHttpError(new HttpErrorResponse({ status: 503, error: 'caído' })).text).toBe('caído');
    expect(describeHttpError(new ApiClientError('lista', 400, [1, { a: 1 }])).text).toContain('lista');
  });

  it('calls SweetAlert2 once for the same visible error', async () => {
    const notifications = TestBed.inject(ErrorNotification);
    const error = new ApiClientError('Credenciales inválidas', 401, null);
    notifications.showHttpError(error);
    notifications.showHttpError(error);
    expect(fire).toHaveBeenCalledTimes(1);
    expect(fire.mock.calls[0][0]).toEqual(
      expect.objectContaining({
        icon: 'error',
        title: 'No autorizado',
        confirmButtonText: 'Aceptar',
      }),
    );
    await Promise.resolve();
  });
});
