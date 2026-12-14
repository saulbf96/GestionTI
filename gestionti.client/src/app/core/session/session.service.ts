import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { AppRole, ROLE_LABELS, Session } from './session.model';

/**
 * Sesión del usuario actual (cuenta propia del sistema y su rol).
 * Solo sirve para mostrar u ocultar menús y botones: los permisos reales
 * se validan en la API en cada petición. La sesión vive en una cookie HttpOnly
 * que JavaScript no puede leer.
 */
@Injectable({ providedIn: 'root' })
export class SessionService {
  private readonly http = inject(HttpClient);
  private readonly current = signal<Session | null>(null);

  readonly session = this.current.asReadonly();

  readonly roles = computed<readonly AppRole[]>(() => this.current()?.roles ?? []);

  readonly debeCambiarContrasena = computed(() => this.current()?.debeCambiarContrasena ?? false);

  /** Usuario del sistema, p. ej. "admin". */
  readonly accountName = computed(() => this.current()?.userName ?? '');

  /** Nombre para mostrar. */
  readonly displayName = computed(() => this.current()?.nombreCompleto || this.accountName());

  /** "Saúl Basilio" → "SB"; "admin" → "AD". */
  readonly initials = computed(() => {
    const palabras = this.displayName().trim().split(/\s+/).filter(Boolean);
    const iniciales =
      palabras.length >= 2 ? palabras[0].charAt(0) + palabras[1].charAt(0) : (palabras[0] ?? '').slice(0, 2);
    return iniciales.toUpperCase();
  });

  /** Rol principal para mostrar (Admin > Técnico > Consulta). */
  readonly roleLabel = computed(() => {
    const roles = this.roles();
    const main = (['Admin', 'Technician', 'ReadOnly'] as const).find((r) => roles.includes(r));
    return main ? ROLE_LABELS[main] : '';
  });

  load(): Observable<Session> {
    return this.http.get<Session>('/api/session').pipe(tap((session) => this.current.set(session)));
  }

  login(usuario: string, contrasena: string): Observable<Session> {
    return this.http
      .post<Session>('/api/auth/login', { usuario, contrasena })
      .pipe(tap((session) => this.current.set(session)));
  }

  cambiarContrasena(datos: { contrasenaActual: string; nuevaContrasena: string; confirmacion: string }): Observable<Session> {
    return this.http
      .post<Session>('/api/auth/cambiar-contrasena', datos)
      .pipe(tap((session) => this.current.set(session)));
  }

  logout(): Observable<void> {
    return this.http.post<void>('/api/auth/logout', {}).pipe(tap(() => this.clear()));
  }

  /** Olvida la sesión en el navegador (la cookie ya expiró o se cerró). */
  clear(): void {
    this.current.set(null);
  }

  hasAnyRole(roles: readonly AppRole[]): boolean {
    return roles.some((role) => this.roles().includes(role));
  }
}
