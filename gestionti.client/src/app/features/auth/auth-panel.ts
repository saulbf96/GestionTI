import { Component } from '@angular/core';
import { LogoUno } from '../../shared/logo-uno/logo-uno';

/** Panel azul de las pantallas de acceso: logo (con su animación) y nombre de la plataforma. */
@Component({
  selector: 'app-auth-panel',
  imports: [LogoUno],
  template: `
    <aside class="panel" aria-label="Plataforma de Gestión y Control">
      <div class="centro">
        <app-logo-uno [ancho]="260" />
        <h2>Plataforma de Gestión y Control</h2>
      </div>
      <small>UNO Contact Solutions Bureau · Área de TI</small>
    </aside>
  `,
  styles: `
    :host {
      display: contents;
    }

    .panel {
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: 32px;
      text-align: center;
      padding: 56px clamp(32px, 6vw, 80px);
      background:
        radial-gradient(circle at 85% 15%, rgb(0 156 222 / 22%), transparent 45%),
        var(--gti-sidebar);
      color: #fff;
    }

    // Logo y nombre centrados vertical y horizontalmente; el pie queda abajo.
    .centro {
      display: flex;
      flex: 1;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      gap: 32px;
    }

    h2 {
      max-width: 20ch;
      margin: 0;
      font-size: clamp(22px, 2.2vw, 30px);
      font-weight: 700;
      line-height: 1.15;
      text-wrap: balance;
    }

    small {
      color: var(--gti-sidebar-section);
      font-size: 13px;
    }

    /* Celular y tablet vertical: el panel azul se oculta; el logo va en el formulario. */
    @media (width < 960px) {
      .panel {
        display: none;
      }
    }
  `,
})
export class AuthPanel {}
