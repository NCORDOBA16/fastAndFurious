import { HttpErrorResponse, HttpInterceptorFn, HttpResponse } from '@angular/common/http';
import { catchError, map, throwError } from 'rxjs';
import { ApiClientError, isApiResponse } from '../../domain/models/api-response.model';

function toClientError(error: HttpErrorResponse): ApiClientError | HttpErrorResponse {
  if (!isApiResponse(error.error)) {
    return error;
  }
  return new ApiClientError(
    error.error.message || 'La solicitud no se pudo completar.',
    error.error.httpCode || error.status,
    error.error.errors,
    error.error,
  );
}

export const unwrapInterceptor: HttpInterceptorFn = (req, next) => {
  return next(req).pipe(
    map((event) => {
      if (!(event instanceof HttpResponse) || !isApiResponse(event.body)) {
        return event;
      }
      const body = event.body;
      if (!body.succeeded) {
        throw new ApiClientError(
          body.message || 'La solicitud no se pudo completar.',
          body.httpCode || event.status,
          body.errors,
          body,
        );
      }
      return event.clone({ body: body.data });
    }),
    catchError((error: unknown) => {
      if (error instanceof ApiClientError) {
        return throwError(() => error);
      }
      if (error instanceof HttpErrorResponse) {
        return throwError(() => toClientError(error));
      }
      return throwError(() => error);
    }),
  );
};
