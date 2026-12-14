import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { Router } from '@angular/router';
import { startWith } from 'rxjs';
import { rutaSegura } from '../../core/session/session.guards';
import { SessionService } from '../../core/session/session.service';
import { LogoUno } from '../../shared/logo-uno/logo-uno';
import { AuthPanel } from './auth-panel';

/** Mismas reglas que PoliticaContrasenas en la API (la API vuelve a validar). */
export function requisitosContrasena(usuario: string, nueva: string) {
  return [
    { id: 'longitud', texto: 'Al menos 12 caracteres', cumple: nueva.length >= 12 },
    { id: 'combinacion', texto: 'Letras y números', cumple: /\p{L}/u.test(nueva) && /\d/.test(nueva) },
    {
      id: 'usuario',
      texto: 'Que no contenga tu usuario',
      cumple: nueva.length > 0 && (!usuario || !nueva.toLowerCase().includes(usuario.toLowerCase())),
    },
  ];
}

/**
 * Cambio de contraseña. Obligatorio al entrar con una contraseña temporal; también se
 * puede usar en cualquier momento desde el menú del usuario.
 */
@Component({
  selector: 'app-cambiar-contrasena-page',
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
  templateUrl: './cambiar-contrasena-page.html',
  styleUrl: './auth.scss',
})
export class CambiarContrasenaPage {
  private readonly session = inject(SessionService);
  private readonly router = inject(Router);

  readonly volver = input<string>();

  protected readonly obligatorio = this.session.debeCambiarContrasena;
  protected readonly usuario = this.session.accountName;

  protected readonly form = new FormGroup(
    {
      contrasenaActual: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
      nuevaContrasena: new FormControl('', {
        nonNullable: true,
        validators: [Validators.required, Validators.maxLength(128), (c) => this.validarRequisitos(c)],
      }),
      confirmacion: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    },
    {
      validators: (g: AbstractControl): ValidationErrors | null => {
        const confirmacion = g.get('confirmacion')!;
        const distinta = confirmacion.value && confirmacion.value !== g.get('nuevaContrasena')!.value;
        // El error se marca en el campo de confirmación.
        const errores = { ...(confirmacion.errors ?? {}) };
        delete errores['noCoincide'];
        confirmacion.setErrors(distinta ? { ...errores, noCoincide: true } : Object.keys(errores).length ? errores : null);
        return null;
      },
    },
  );

  private readonly nueva = toSignal(
    this.form.controls.nuevaContrasena.valueChanges.pipe(startWith('')),
    { initialValue: '' },
  );

  protected readonly requisitos = computed(() => requisitosContrasena(this.usuario(), this.nueva()));

  protected readonly ver = signal(false);
  protected readonly guardando = signal(false);
  protected readonly error = signal<string | null>(null);

  protected guardar(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.guardando()) {
      return;
    }
    this.error.set(null);
    this.guardando.set(true);

    this.session.cambiarContrasena(this.form.getRawValue()).subscribe({
      next: () => {
        this.guardando.set(false);
        void this.router.navigateByUrl(rutaSegura(this.volver()));
      },
      error: (error: HttpErrorResponse) => {
        this.guardando.set(false);
        const problema = error.error as { errors?: Record<string, string[]>; detail?: string } | null;
        if (error.status === 400 && problema?.errors) {
          for (const [campo, mensajes] of Object.entries(problema.errors)) {
            const control = this.form.get(campo);
            if (control) {
              control.setErrors({ servidor: mensajes.join(' ') });
            } else {
              this.error.set(mensajes.join(' '));
            }
          }
        } else {
          this.error.set('No se pudo cambiar la contraseña. Inténtalo de nuevo; si continúa, avisa al área de TI.');
        }
      },
    });
  }

  protected cancelar(): void {
    void this.router.navigateByUrl(rutaSegura(this.volver()));
  }

  protected salir(): void {
    this.session.logout().subscribe({
      complete: () => void this.router.navigate(['/login']),
      error: () => void this.router.navigate(['/login']),
    });
  }

  protected mensaje(campo: 'contrasenaActual' | 'nuevaContrasena' | 'confirmacion'): string {
    const e = this.form.controls[campo].errors;
    if (!e) {
      return '';
    }
    if (e['servidor']) {
      return e['servidor'] as string;
    }
    if (e['required']) {
      return 'Campo obligatorio.';
    }
    if (e['noCoincide']) {
      return 'No coincide con la nueva contraseña.';
    }
    if (e['maxlength']) {
      return 'Máximo 128 caracteres.';
    }
    if (e['requisitos']) {
      return 'No cumple los requisitos de abajo.';
    }
    return 'Revisa este dato.';
  }

  private validarRequisitos(control: AbstractControl<string>): ValidationErrors | null {
    const valor = control.value ?? '';
    if (!valor) {
      return null;
    }
    return requisitosContrasena(this.session.accountName(), valor).every((r) => r.cumple) ? null : { requisitos: true };
  }
}
