import { Component, computed, inject, output, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatIconModule } from '@angular/material/icon';
import { IsActiveMatchOptions, NavigationEnd, Router, RouterLink, RouterLinkActive } from '@angular/router';
import { filter, map, startWith } from 'rxjs';
import { SessionService } from '../../core/session/session.service';
import { LogoUno } from '../../shared/logo-uno/logo-uno';
import { NAVIGATION, NavItem } from '../navigation';

const EXACTA: IsActiveMatchOptions = { paths: 'exact', queryParams: 'ignored', fragment: 'ignored', matrixParams: 'ignored' };
const PARCIAL: IsActiveMatchOptions = { paths: 'subset', queryParams: 'ignored', fragment: 'ignored', matrixParams: 'ignored' };

/**
 * Barra lateral (azul UNO) con el menú filtrado por rol. Cada sección ("Operación",
 * "Control") se abre y cierra; la sección de la pantalla actual se marca y se abre sola.
 */
@Component({
  selector: 'app-sidebar',
  imports: [RouterLink, RouterLinkActive, MatIconModule, LogoUno],
  templateUrl: './sidebar.html',
  styleUrl: './sidebar.scss',
})
export class Sidebar {
  private readonly session = inject(SessionService);
  private readonly router = inject(Router);

  /** Se emite al elegir una opción (en pantallas chicas cierra el menú). */
  readonly navigated = output<void>();

  /** URL actual (se actualiza en cada navegación). */
  private readonly url = toSignal(
    this.router.events.pipe(
      filter((e) => e instanceof NavigationEnd),
      map(() => this.router.url),
      startWith(this.router.url),
    ),
    { initialValue: this.router.url },
  );

  /** Secciones que el usuario cerró a mano (las demás se muestran abiertas). */
  private readonly cerradas = signal<ReadonlySet<string>>(new Set());

  protected readonly sections = computed(() => {
    this.url();
    return NAVIGATION.map((section) => {
      const items = section.items.filter((item) => !item.roles || this.session.hasAnyRole(item.roles));
      return { ...section, items, activa: items.some((item) => this.estaActivo(item)) };
    }).filter((section) => section.items.length > 0);
  });

  protected abierta(titulo: string, activa: boolean): boolean {
    // La sección de la pantalla actual siempre se ve abierta.
    return activa || !this.cerradas().has(titulo);
  }

  protected alternar(titulo: string, activa: boolean): void {
    if (activa) {
      return;
    }
    this.cerradas.update((actual) => {
      const nuevas = new Set(actual);
      if (nuevas.has(titulo)) {
        nuevas.delete(titulo);
      } else {
        nuevas.add(titulo);
      }
      return nuevas;
    });
  }

  protected idSeccion(titulo: string): string {
    return `menu-${titulo.normalize('NFD').replace(/[^\w]/g, '').toLowerCase()}`;
  }

  private estaActivo(item: NavItem): boolean {
    return this.router.isActive(this.router.parseUrl(item.route), item.exact ? EXACTA : PARCIAL);
  }
}
