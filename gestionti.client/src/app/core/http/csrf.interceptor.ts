import { HttpInterceptorFn } from '@angular/common/http';

/** Encabezado que la API exige en POST/PUT/PATCH/DELETE (protección CSRF). */
export const CSRF_HEADER = 'X-GestionTI-Csrf';

const METODOS_SEGUROS = new Set(['GET', 'HEAD', 'OPTIONS']);

/**
 * Agrega el encabezado anti-CSRF a las peticiones que modifican datos en /api.
 * Un sitio externo no puede agregarlo, así que no puede usar la sesión de Windows del usuario.
 */
export const csrfInterceptor: HttpInterceptorFn = (req, next) => {
  if (METODOS_SEGUROS.has(req.method) || !req.url.startsWith('/api/')) {
    return next(req);
  }
  return next(req.clone({ setHeaders: { [CSRF_HEADER]: '1' } }));
};
