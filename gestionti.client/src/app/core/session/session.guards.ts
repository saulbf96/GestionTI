import { HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { CanActivateFn, Router, UrlTree } from '@angular/router';
import { catchError, map, Observable, of } from 'rxjs';
import { AppRole } from './session.model';
import { SessionService } from './session.service';

/** Solo rutas internas: evita redirecciones abiertas (?volver=https://otro-sitio). */
export function rutaSegura(volver: string | null | undefined): string {
  return volver && volver.startsWith('/') && !volver.startsWith('//') && !volver.startsWith('/\\') ? volver : '/';
}

/** Carga la sesión (si no está cargada). null = no hay sesión (401). */
function cargarSesion(): Observable<boolean | UrlTree | null> {
  const session = inject(SessionService);
  const router = inject(Router);
  if (session.session()) {
    return of(true);
  }
  return session.load().pipe(
    map(() => true),
    catchError((error: HttpErrorResponse) =>
      of(
        error.status === 401
          ? null
          : router.createUrlTree(['/sin-acceso'], { queryParams: { motivo: error.status || 'red' } }),
      ),
    ),
  );
}

/**
 * Protege la aplicación: sin sesión → inicio de sesión (regresa a la pantalla pedida);
 * con contraseña temporal → cambio de contraseña obligatorio.
 */
export const sessionGuard: CanActivateFn = (_route, state) => {
  const session = inject(SessionService);
  const router = inject(Router);
  return cargarSesion().pipe(
    map((resultado) => {
      if (resultado === null) {
        return router.createUrlTree(['/login'], { queryParams: state.url !== '/' ? { volver: state.url } : {} });
      }
      if (resultado !== true) {
        return resultado;
      }
      return session.debeCambiarContrasena()
        ? router.createUrlTree(['/cambiar-contrasena'], { queryParams: state.url !== '/' ? { volver: state.url } : {} })
        : true;
    }),
  );
};

/** Pantalla de inicio de sesión: si ya hay sesión, entra directo. */
export const loginGuard: CanActivateFn = (route) => {
  const session = inject(SessionService);
  const router = inject(Router);
  return cargarSesion().pipe(
    map((resultado) => {
      if (resultado !== true) {
        return true;
      }
      return session.debeCambiarContrasena()
        ? router.createUrlTree(['/cambiar-contrasena'])
        : router.parseUrl(rutaSegura(route.queryParamMap.get('volver')));
    }),
  );
};

/** Cambio de contraseña: exige sesión (aunque la contraseña sea temporal). */
export const cambioContrasenaGuard: CanActivateFn = () => {
  const router = inject(Router);
  return cargarSesion().pipe(map((resultado) => (resultado === null ? router.createUrlTree(['/login']) : resultado)));
};

/**
 * Oculta pantallas según el rol (solo interfaz; la API vuelve a validar).
 * Si el usuario no tiene el rol, regresa al Resumen.
 */
export function roleGuard(...roles: AppRole[]): CanActivateFn {
  return () => {
    const session = inject(SessionService);
    return session.hasAnyRole(roles) ? true : inject(Router).createUrlTree(['/']);
  };
}
