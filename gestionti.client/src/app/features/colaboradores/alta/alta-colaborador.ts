import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, ElementRef, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import {
  AbstractControl,
  AsyncValidatorFn,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  ValidationErrors,
  ValidatorFn,
  Validators,
} from '@angular/forms';
import { MatAutocompleteModule, MatAutocompleteSelectedEvent } from '@angular/material/autocomplete';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatRadioModule } from '@angular/material/radio';
import { MatSelectModule } from '@angular/material/select';
import { RouterLink } from '@angular/router';
import { catchError, debounceTime, distinctUntilChanged, map, Observable, of, startWith, switchMap, timer } from 'rxjs';
import { CatalogosService } from '../../../shared/catalogos/catalogos.service';
import { PageHeader } from '../../../shared/page-header/page-header';
import {
  AltaColaborador,
  ColaboradorFicha,
  ColaboradorResumen,
  hoyIso,
  nombreCompleto,
  ProblemaApi,
  sumarDias,
  usuarioSugerido,
} from '../colaboradores.models';
import { ColaboradoresService } from '../colaboradores.service';

/** Nombre de cada campo para el resumen de errores ("Corrige 2 campos: ..."). */
const ETIQUETAS: Record<string, string> = {
  noEmpleado: 'No. de empleado',
  nombres: 'Nombre(s)',
  apellidoPaterno: 'Apellido paterno',
  apellidoMaterno: 'Apellido materno',
  correo: 'Correo corporativo',
  fechaIngreso: 'Fecha de ingreso',
  idArea: 'Área',
  idCampana: 'Campaña',
  idPuesto: 'Puesto',
  jefe: 'Jefe directo',
  idTipoUsuario: 'Tipo de usuario',
};

const FECHA_MINIMA = '1980-01-01';
const NO_EMPLEADO = /^[A-Za-z0-9-]+$/;
const CORREO = /^[^\s@,;<>()"']+@[^\s@,;<>()"']+\.[^\s@,;<>()"']+$/;

/** Fecha de ingreso entre 1980 y hoy + 90 días (misma regla que el SP). */
function fechaIngresoValida(): ValidatorFn {
  return (control: AbstractControl<string>): ValidationErrors | null => {
    const valor = control.value;
    if (!valor) {
      return null;
    }
    return valor < FECHA_MINIMA || valor > sumarDias(hoyIso(), 90) ? { fechaFueraDeRango: true } : null;
  };
}

type Pantalla = 'captura' | 'guardado';

/**
 * Alta de colaborador, paso 1 "Datos". El colaborador queda PENDIENTE; la cuenta de red
 * (paso 2), el equipo (3) y la responsiva (4) se habilitan con sus módulos.
 * Validación en vivo del No. de empleado y del correo contra la base de datos.
 */
@Component({
  selector: 'app-alta-colaborador',
  imports: [
    PageHeader,
    RouterLink,
    ReactiveFormsModule,
    MatAutocompleteModule,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
    MatRadioModule,
    MatSelectModule,
  ],
  templateUrl: './alta-colaborador.html',
  styleUrl: './alta-colaborador.scss',
})
export class AltaColaboradorPage {
  private readonly api = inject(ColaboradoresService);
  private readonly catalogos = inject(CatalogosService);
  private readonly resumenErrores = viewChild<ElementRef<HTMLElement>>('resumenErrores');

  protected readonly breadcrumbs = [{ label: 'Colaboradores', link: '/usuarios' }];
  protected readonly fechaMinima = FECHA_MINIMA;
  protected readonly fechaMaxima = sumarDias(hoyIso(), 90);
  protected readonly nombreCompleto = nombreCompleto;

  protected readonly areas = toSignal(this.catalogos.listar('areas'), { initialValue: [] });
  protected readonly campanas = toSignal(this.catalogos.listar('campanas'), { initialValue: [] });
  protected readonly puestos = toSignal(this.catalogos.listar('puestos'), { initialValue: [] });
  protected readonly tiposUsuario = toSignal(this.catalogos.listar('tipos-usuario'), { initialValue: [] });

  protected readonly form = new FormGroup({
    noEmpleado: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(20), Validators.pattern(NO_EMPLEADO)],
      asyncValidators: [this.unicoEnBaseDeDatos('noEmpleado')],
    }),
    nombres: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(100)] }),
    apellidoPaterno: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(100)],
    }),
    apellidoMaterno: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(100)] }),
    correo: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(254), Validators.pattern(CORREO)],
      asyncValidators: [this.unicoEnBaseDeDatos('correo')],
    }),
    fechaIngreso: new FormControl(hoyIso(), {
      nonNullable: true,
      validators: [Validators.required, fechaIngresoValida()],
    }),
    idArea: new FormControl<number | null>(null, { validators: [Validators.required] }),
    idCampana: new FormControl<number | null>(null, { validators: [Validators.required] }),
    idPuesto: new FormControl<number | null>(null, { validators: [Validators.required] }),
    jefe: new FormControl<ColaboradorResumen | string | null>(null, { validators: [this.jefeSeleccionado()] }),
    idTipoUsuario: new FormControl<number | null>(null, { validators: [Validators.required] }),
  });

  /** Valores del formulario como signal (para la vista previa y las validaciones). */
  private readonly valores = toSignal(this.form.valueChanges.pipe(startWith(this.form.value)), {
    initialValue: this.form.value,
  });
  private readonly estadoForm = toSignal(this.form.statusChanges.pipe(startWith(this.form.status)), {
    initialValue: this.form.status,
  });

  protected readonly pantalla = signal<Pantalla>('captura');
  protected readonly guardando = signal(false);
  protected readonly intentoGuardar = signal(false);
  protected readonly erroresGenerales = signal<string[]>([]);
  protected readonly creado = signal<ColaboradorFicha | null>(null);

  protected readonly usuario = computed(() => {
    const v = this.valores();
    return usuarioSugerido(v.nombres ?? '', v.apellidoPaterno ?? '');
  });

  protected readonly campanaSeleccionada = computed(
    () => this.campanas().find((c) => c.id === this.valores().idCampana)?.nombre ?? null,
  );

  /** Lista de la tarjeta "Validaciones" (se actualiza mientras se captura). */
  protected readonly validaciones = computed(() => {
    this.estadoForm();
    const v = this.valores();
    const estado = (control: AbstractControl, tieneValor: boolean): 'ok' | 'error' | 'pendiente' | 'revisando' =>
      control.pending ? 'revisando' : !tieneValor ? 'pendiente' : control.valid ? 'ok' : 'error';
    const c = this.form.controls;
    return [
      { id: 'no-empleado', texto: 'No. de empleado único', estado: estado(c.noEmpleado, !!v.noEmpleado) },
      { id: 'campana', texto: 'Campaña seleccionada', estado: v.idCampana ? 'ok' : this.intentoGuardar() ? 'error' : 'pendiente' },
      { id: 'correo', texto: 'Correo sin duplicar', estado: v.correo ? estado(c.correo, true) : 'pendiente' },
      { id: 'fecha', texto: 'Fecha de ingreso válida', estado: estado(c.fechaIngreso, !!v.fechaIngreso) },
      { id: 'ad', texto: 'Usuario de red disponible en AD', estado: 'paso2' },
    ] as const;
  });

  protected readonly pendientes = computed(
    () => this.validaciones().filter((x) => x.estado === 'error' || x.estado === 'revisando').length,
  );

  /** Campos con error para el resumen de arriba (solo después de intentar guardar). */
  protected readonly camposConError = computed(() => {
    this.estadoForm();
    this.valores();
    if (!this.intentoGuardar()) {
      return [];
    }
    return Object.entries(this.form.controls)
      .filter(([, control]) => control.invalid)
      .map(([nombre]) => ({ nombre, etiqueta: ETIQUETAS[nombre] ?? nombre }));
  });

  /** Sugerencias de jefe directo (busca después de 2 letras). */
  protected readonly jefes = toSignal(
    this.form.controls.jefe.valueChanges.pipe(
      map((v) => (typeof v === 'string' ? v.trim() : '')),
      debounceTime(250),
      distinctUntilChanged(),
      switchMap((texto) =>
        texto.length < 2
          ? of<ColaboradorResumen[]>([])
          : this.api.buscar(texto).pipe(
              map((p) => p.items.filter((c) => c.estatus !== 'INACTIVO')),
              catchError(() => of<ColaboradorResumen[]>([])),
            ),
      ),
      takeUntilDestroyed(),
    ),
    { initialValue: [] },
  );

  protected mostrarJefe = (c: ColaboradorResumen | string | null): string =>
    !c ? '' : typeof c === 'string' ? c : `${nombreCompleto(c)} · ${c.noEmpleado}`;

  protected jefeElegido(evento: MatAutocompleteSelectedEvent): void {
    this.form.controls.jefe.setValue(evento.option.value as ColaboradorResumen);
  }

  protected guardar(): void {
    this.intentoGuardar.set(true);
    this.erroresGenerales.set([]);
    this.form.markAllAsTouched();

    if (this.form.pending) {
      // Espera a que terminen las validaciones en vivo y vuelve a intentar.
      timer(150).subscribe(() => this.guardar());
      return;
    }
    if (this.form.invalid) {
      this.enfocarResumen();
      return;
    }

    const v = this.form.getRawValue();
    const jefe = v.jefe && typeof v.jefe === 'object' ? v.jefe.id : null;
    const alta: AltaColaborador = {
      noEmpleado: v.noEmpleado.trim().toUpperCase(),
      nombres: v.nombres.trim(),
      apellidoPaterno: v.apellidoPaterno.trim(),
      apellidoMaterno: v.apellidoMaterno.trim() || null,
      correo: v.correo.trim().toLowerCase() || null,
      fechaIngreso: v.fechaIngreso,
      idArea: v.idArea!,
      idCampana: v.idCampana!,
      idPuesto: v.idPuesto!,
      idTipoUsuario: v.idTipoUsuario!,
      idJefeDirecto: jefe,
    };

    this.guardando.set(true);
    this.api.crear(alta).subscribe({
      next: (creado) => {
        this.guardando.set(false);
        this.creado.set(creado);
        this.pantalla.set('guardado');
        window.scrollTo?.({ top: 0 });
      },
      error: (error: HttpErrorResponse) => {
        this.guardando.set(false);
        this.aplicarErroresDelServidor(error);
      },
    });
  }

  protected registrarOtro(): void {
    this.form.reset();
    this.form.controls.fechaIngreso.setValue(hoyIso());
    this.intentoGuardar.set(false);
    this.erroresGenerales.set([]);
    this.creado.set(null);
    this.pantalla.set('captura');
  }

  protected irAlCampo(nombre: string): void {
    document.querySelector<HTMLElement>(`[data-campo="${nombre}"] input, [data-campo="${nombre}"] mat-select, [data-campo="${nombre}"] mat-radio-button input`)?.focus();
  }

  protected mensaje(nombre: keyof typeof this.form.controls): string {
    const e = this.form.controls[nombre].errors;
    if (!e) {
      return '';
    }
    if (e['servidor']) {
      return e['servidor'] as string;
    }
    if (e['required']) {
      return 'Campo obligatorio.';
    }
    if (e['maxlength']) {
      return `Máximo ${(e['maxlength'] as { requiredLength: number }).requiredLength} caracteres.`;
    }
    if (e['pattern']) {
      return nombre === 'correo'
        ? 'El correo no tiene un formato válido.'
        : 'Solo letras sin acento, números y guion (-).';
    }
    if (e['fechaFueraDeRango']) {
      return 'La fecha debe estar entre 1980 y los próximos 90 días.';
    }
    if (e['jefeNoSeleccionado']) {
      return 'Elige al jefe de la lista o deja el campo vacío.';
    }
    if (e['duplicado']) {
      return e['duplicado'] as string;
    }
    return 'Revisa este dato.';
  }

  /** Errores 400/409 de la API: cada uno en su campo; los generales, arriba. */
  private aplicarErroresDelServidor(error: HttpErrorResponse): void {
    const problema = (error.error ?? {}) as ProblemaApi;
    const generales: string[] = [];

    if (error.status === 400 || error.status === 409) {
      for (const [campo, mensajes] of Object.entries(problema.errors ?? {})) {
        const nombre = campo === 'idJefeDirecto' ? 'jefe' : campo;
        const control = this.form.get(nombre);
        if (control && nombre) {
          control.setErrors({ ...(control.errors ?? {}), servidor: mensajes[0] });
          control.markAsTouched();
        } else {
          generales.push(...mensajes);
        }
      }
      if (generales.length === 0 && !problema.errors) {
        generales.push(problema.detail ?? 'Revisa los datos capturados.');
      }
    } else if (error.status === 403) {
      generales.push(problema.detail ?? 'No tienes permiso para dar de alta colaboradores.');
    } else {
      const traza = problema.traceId ? ` (folio de error: ${problema.traceId})` : '';
      generales.push(`No se pudo guardar. Inténtalo de nuevo; si continúa, avisa al área de TI${traza}.`);
    }

    this.erroresGenerales.set(generales);
    this.enfocarResumen();
  }

  private enfocarResumen(): void {
    setTimeout(() => this.resumenErrores()?.nativeElement.focus());
  }

  /** El jefe debe elegirse de la lista (no texto libre). */
  private jefeSeleccionado(): ValidatorFn {
    return (control: AbstractControl): ValidationErrors | null =>
      typeof control.value === 'string' && control.value.trim() !== '' ? { jefeNoSeleccionado: true } : null;
  }

  /** Revisa en la base de datos (400 ms después de dejar de escribir) que no esté repetido. */
  private unicoEnBaseDeDatos(campo: 'noEmpleado' | 'correo'): AsyncValidatorFn {
    return (control: AbstractControl<string>): Observable<ValidationErrors | null> => {
      const valor = (control.value ?? '').trim();
      if (!valor || control.hasError('pattern') || control.hasError('maxlength')) {
        return of(null);
      }
      return timer(400).pipe(
        switchMap(() => this.api.validar({ [campo]: valor })),
        map((problemas) => {
          const p = problemas.find((x) => x.campo === campo);
          return p ? { duplicado: p.mensaje } : null;
        }),
        // Si la validación en vivo falla, el SP vuelve a validar al guardar.
        catchError(() => of(null)),
      );
    };
  }
}
