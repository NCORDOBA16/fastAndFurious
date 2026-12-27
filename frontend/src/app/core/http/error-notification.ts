import { HttpErrorResponse } from '@angular/common/http';
import { Service } from '@angular/core';
import Swal from 'sweetalert2';
import { ApiClientError } from '../../domain/models/api-response.model';

export interface HttpErrorAlert {
  title: string;
  text: string;
}

export function statusOfHttpError(error: unknown): number {
  if (error instanceof ApiClientError) {
    return error.httpCode;
  }
  if (error instanceof HttpErrorResponse) {
    return error.status;
  }
  return 0;
}

function formatErrors(errors: unknown): string {
  if (errors == null || errors === '') {
    return '';
  }
  if (typeof errors === 'string') {
    return errors;
  }
  if (Array.isArray(errors)) {
    return errors
      .map((item) => {
        if (typeof item === 'string') {
          return item;
        }
        if (item && typeof item === 'object') {
          return JSON.stringify(item);
        }
        return String(item);
      })
      .filter((item) => item.length > 0)
      .join('\n');
  }
  if (typeof errors === 'object') {
    return Object.entries(errors as Record<string, unknown>)
      .map(([key, value]) => `${key}: ${typeof value === 'string' ? value : JSON.stringify(value)}`)
      .join('\n');
  }
  return String(errors);
}

function titleFor(status: number): string {
  switch (status) {
    case 400:
      return 'Solicitud inválida';
    case 401:
      return 'No autorizado';
    case 403:
      return 'Acceso denegado';
    case 404:
      return 'No encontrado';
    case 422:
      return 'Datos no válidos';
    default:
      return status >= 500 ? 'Error del servidor' : 'No se pudo completar la solicitud';
  }
}

function fallbackText(status: number): string {
  if (status === 0) {
    return 'No hay conexión con el servidor. Intente de nuevo.';
  }
  return 'La solicitud no se pudo completar.';
}

function readWrapper(error: HttpErrorResponse): { message: string; errors: unknown } {
  const body = error.error as { message?: string | null; errors?: unknown } | string | null;
  if (body && typeof body === 'object') {
    return { message: body.message || '', errors: body.errors ?? null };
  }
  if (typeof body === 'string' && body.trim()) {
    return { message: body, errors: null };
  }
  return { message: error.message, errors: null };
}

export function describeHttpError(error: unknown): HttpErrorAlert {
  const status = statusOfHttpError(error);
  let message = '';
  let errors: unknown = null;

  if (error instanceof ApiClientError) {
    message = error.message;
    errors = error.errors;
  } else if (error instanceof HttpErrorResponse) {
    const wrapper = readWrapper(error);
    message = wrapper.message;
    errors = wrapper.errors;
  } else if (error instanceof Error) {
    message = error.message;
  }

  const details = formatErrors(errors);
  const parts = [message, details].filter((part, index, all) => part.length > 0 && all.indexOf(part) === index);
  const networkFailure = error instanceof HttpErrorResponse && status === 0;
  return {
    title: networkFailure ? 'Sin conexión' : titleFor(status),
    text: parts.join('\n') || (networkFailure ? fallbackText(0) : fallbackText(status === 0 ? 1 : status)),
  };
}

function escapeHtml(value: string): string {
  return value
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

@Service()
export class ErrorNotification {
  private openKey: string | null = null;

  showHttpError(error: unknown): void {
    const alert = describeHttpError(error);
    const key = `${alert.title}|${alert.text}`;
    if (this.openKey === key) {
      return;
    }
    this.openKey = key;
    void Swal.fire({
      icon: 'error',
      title: alert.title,
      html: escapeHtml(alert.text).replace(/\n/g, '<br>'),
      confirmButtonText: 'Aceptar',
      confirmButtonColor: '#9b1c1c',
    }).finally(() => {
      if (this.openKey === key) {
        this.openKey = null;
      }
    });
  }
}
