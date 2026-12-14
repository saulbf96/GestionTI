import { registerLocaleData } from '@angular/common';
import { provideHttpClient, withInterceptors, withInterceptorsFromDi } from '@angular/common/http';
import localeEsMx from '@angular/common/locales/es-MX';
import {
  ApplicationConfig,
  inject,
  LOCALE_ID,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
} from '@angular/core';
import { MatIconRegistry } from '@angular/material/icon';
import { MatPaginatorIntl } from '@angular/material/paginator';
import { provideRouter, TitleStrategy, withComponentInputBinding } from '@angular/router';
import { routes } from './app.routes';
import { AppTitleStrategy } from './core/app-title-strategy';
import { csrfInterceptor } from './core/http/csrf.interceptor';
import { sesionExpiradaInterceptor } from './core/http/sesion-expirada.interceptor';
import { PaginatorIntlEs } from './core/paginator-intl';

// Fechas, números y moneda con formato de México (24/11/2026, 1,850).
registerLocaleData(localeEsMx);



export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes, withComponentInputBinding()),
    // csrfInterceptor: encabezado anti-CSRF que la API exige en los cambios.
    // sesionExpiradaInterceptor: si la sesión vence, manda al inicio de sesión.
    provideHttpClient(withInterceptors([csrfInterceptor, sesionExpiradaInterceptor]), withInterceptorsFromDi()),
    { provide: LOCALE_ID, useValue: 'es-MX' },
    { provide: TitleStrategy, useClass: AppTitleStrategy },
    { provide: MatPaginatorIntl, useClass: PaginatorIntlEs },
    // Íconos Material Symbols servidos localmente (paquete material-symbols).
    provideAppInitializer(() => {
      inject(MatIconRegistry).setDefaultFontSetClass('material-symbols-outlined');
    }),
  ],
};
