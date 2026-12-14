import { Component, input } from '@angular/core';

/**
 * Logo oficial de UNO Contact Solutions Bureau (1csb.mx), versión blanca para fondos azules.
 * Va en piezas para que el símbolo gire y la palabra UNO dé una vuelta como moneda al aparecer.
 * Respeta "reducir animaciones" del sistema operativo.
 */
@Component({
  selector: 'app-logo-uno',
  template: `
    <div class="logo" role="img" aria-label="UNO Contact Solutions Bureau" [style.width.px]="ancho()">
      <img class="texto" src="brand/logo-uno-blanco-texto.png" width="176" height="64" alt="" />
      <img class="simbolo" src="brand/logo-uno-blanco-simbolo.png" width="52" height="49" alt="" />
      <img class="uno" src="brand/logo-uno-blanco-uno.png" width="116" height="49" alt="" />
    </div>
  `,
  styles: `
    :host {
      display: block;
    }

    .logo {
      position: relative;
      max-width: 100%;
    }

    .texto {
      display: block;
      width: 100%;
      height: auto;
    }

    .simbolo,
    .uno {
      position: absolute;
      top: 0;
      height: auto;
      animation-duration: 1.4s;
      animation-timing-function: cubic-bezier(0.34, 1.3, 0.5, 1);
      animation-delay: 0.2s;
      animation-fill-mode: both;
    }

    .simbolo {
      left: 0;
      width: 29.83%;
      animation-name: giro;
    }

    .uno {
      left: 32.94%;
      width: 66.17%;
      animation-name: giro-moneda;
    }

    @keyframes giro {
      from {
        opacity: 0;
        transform: rotate(-360deg) scale(0.6);
      }
      35% {
        opacity: 1;
      }
      to {
        opacity: 1;
        transform: rotate(0deg) scale(1);
      }
    }

    @keyframes giro-moneda {
      from {
        opacity: 0;
        transform: perspective(400px) rotateY(-360deg) scale(0.8);
      }
      35% {
        opacity: 1;
      }
      to {
        opacity: 1;
        transform: perspective(400px) rotateY(0deg) scale(1);
      }
    }

    @media (prefers-reduced-motion: reduce) {
      .simbolo,
      .uno {
        animation: none;
      }
    }
  `,
})
export class LogoUno {
  /** Ancho en px (el alto se ajusta solo). */
  readonly ancho = input(176);
}
