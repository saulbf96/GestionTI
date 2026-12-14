import { Component, ElementRef, inject, output, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { Router, RouterLink } from '@angular/router';
import { SessionService } from '../../core/session/session.service';

/** Barra superior: menú, buscador (Ctrl K), notificaciones y menú del usuario. */
@Component({
  selector: 'app-topbar',
  imports: [MatButtonModule, MatIconModule, MatMenuModule, RouterLink],
  templateUrl: './topbar.html',
  styleUrl: './topbar.scss',
  host: {
    '(document:keydown.control.k)': 'focusSearch($event)',
    '(document:keydown.meta.k)': 'focusSearch($event)',
  },
})
export class Topbar {
  private readonly session = inject(SessionService);
  private readonly searchInput = viewChild.required<ElementRef<HTMLInputElement>>('search');

  readonly menuToggle = output<void>();

  protected readonly router = inject(Router);
  protected readonly accountName = this.session.accountName;
  protected readonly displayName = this.session.displayName;
  protected readonly initials = this.session.initials;
  protected readonly roleLabel = this.session.roleLabel;

  protected cerrarSesion(): void {
    const ir = () => void this.router.navigate(['/login']);
    this.session.logout().subscribe({ complete: ir, error: () => (this.session.clear(), ir()) });
  }

  protected focusSearch(event: Event): void {
    event.preventDefault();
    this.searchInput().nativeElement.focus();
  }
}
