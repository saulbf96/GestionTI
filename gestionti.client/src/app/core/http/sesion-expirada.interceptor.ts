import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { SessionService } from '../session/session.service';

/** Rutas donde un 401 es una respuesta normal (no una sesión vencida). */
const SIN_REDIRECCION = ['/api/auth/', '/api/session'];

/**
 * Si la sesión vence (8 h, cuenta desactivada o contraseña cambiada en otro equipo),
 * la API responde 401: se manda al inicio de sesión y después se regresa a la misma pantalla.
 */
export const sesionExpiradaInterceptor: HttpInterceptorFn = (req, next) => {
  const router = inject(Router);
  const session = inject(SessionService);
  return next(req).pipe(
    catchError((error: unknown) => {
      if (
        error instanceof HttpErrorResponse &&
        error.status === 401 &&
        req.url.startsWith('/api/') &&
        !SIN_REDIRECCION.some((ruta) => req.url.startsWith(ruta)) &&
        !router.url.startsWith('/login')
      ) {
        session.clear();
        void router.navigate(['/login'], { queryParams: { volver: router.url, motivo: 'expirada' } });
      }
      return throwError(() => error);
    }),
  );
};
