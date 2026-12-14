import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { Router } from '@angular/router';
import { rutaSegura } from '../../core/session/session.guards';
import { SessionService } from '../../core/session/session.service';
import { LogoUno } from '../../shared/logo-uno/logo-uno';
import { AuthPanel } from './auth-panel';

/**
 * Inicio de sesión con la cuenta que asigna el área de TI (no es la cuenta de Windows).
 * El mensaje de error es siempre el mismo, exista o no el usuario.
 */
@Component({
  selector: 'app-login-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
    LogoUno,
    AuthPanel,
  ],
  templateUrl: './login-page.html',
  styleUrl: './auth.scss',
})
export class LoginPage {
  private readonly session = inject(SessionService);
  private readonly router = inject(Router);

  /** ?volver= pantalla a la que se regresa después de entrar. */
  readonly volver = input<string>();
  /** ?motivo=expirada cuando la sesión venció. */
  readonly motivo = input<string>();

  protected readonly form = new FormGroup({
    usuario: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(100)] }),
    contrasena: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(256)] }),
  });

  protected readonly verContrasena = signal(false);
  protected readonly entrando = signal(false);
  protected readonly error = signal<string | null>(null);

  protected entrar(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.entrando()) {
      return;
    }
    this.error.set(null);
    this.entrando.set(true);
    const { usuario, contrasena } = this.form.getRawValue();

    this.session.login(usuario.trim(), contrasena).subscribe({
      next: (sesion) => {
        this.entrando.set(false);
        const destino = rutaSegura(this.volver());
        void this.router.navigateByUrl(
          sesion.debeCambiarContrasena
            ? this.router.createUrlTree(['/cambiar-contrasena'], { queryParams: destino !== '/' ? { volver: destino } : {} })
            : destino,
        );
      },
      error: (error: HttpErrorResponse) => {
        this.entrando.set(false);
        // La contraseña se borra siempre después de un intento fallido.
        this.form.controls.contrasena.reset();
        const detalle = (error.error as { detail?: string } | null)?.detail;
        this.error.set(
          error.status === 401 || error.status === 429
            ? (detalle ?? 'No se pudo iniciar sesión.')
            : 'No hay conexión con el servidor. Inténtalo de nuevo; si continúa, avisa al área de TI.',
        );
      },
    });
  }
}
