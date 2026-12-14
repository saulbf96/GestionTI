import { Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { ActivatedRoute, ParamMap, Router, RouterLink } from '@angular/router';
import {
  catchError,
  combineLatest,
  debounceTime,
  distinctUntilChanged,
  forkJoin,
  map,
  of,
  startWith,
  Subject,
  switchMap,
  tap,
} from 'rxjs';
import { OPERATOR_ROLES } from '../../../core/session/session.model';
import { SessionService } from '../../../core/session/session.service';
import { CatalogosService } from '../../../shared/catalogos/catalogos.service';
import { PageHeader } from '../../../shared/page-header/page-header';
import {
  ColaboradorResumen,
  ConteoColaboradores,
  ESTATUS_LABEL,
  EstatusColaborador,
  fechaCorta,
  FiltroColaboradores,
  iniciales,
  nombreCompleto,
  Pagina,
} from '../colaboradores.models';
import { ColaboradoresService } from '../colaboradores.service';

const TAMANOS = [10, 25, 50, 100] as const;
const numero = new Intl.NumberFormat('es-MX');

interface Pestana {
  estatus: EstatusColaborador | null;
  label: string;
  conteo: keyof ConteoColaboradores;
  testId: string;
}

const PESTANAS: readonly Pestana[] = [
  { estatus: null, label: 'Todos', conteo: 'todos', testId: 'todos' },
  { estatus: 'ACTIVO', label: 'Activos', conteo: 'activos', testId: 'activos' },
  { estatus: 'PENDIENTE', label: 'Pendientes', conteo: 'pendientes', testId: 'pendientes' },
  { estatus: 'INACTIVO', label: 'Inactivos', conteo: 'inactivos', testId: 'inactivos' },
];

/** Lee los filtros de la URL (?buscar=&estatus=&area=&campana=&pagina=&tamano=). */
function leerFiltros(q: ParamMap): FiltroColaboradores {
  const entero = (valor: string | null, defecto: number | null) => {
    const n = Number(valor);
    return Number.isInteger(n) && n > 0 ? n : defecto;
  };
  const estatus = q.get('estatus')?.toUpperCase();
  const tamano = entero(q.get('tamano'), 25)!;
  return {
    buscar: (q.get('buscar') ?? '').trim(),
    estatus: estatus === 'ACTIVO' || estatus === 'PENDIENTE' || estatus === 'INACTIVO' ? estatus : null,
    idArea: entero(q.get('area'), null),
    idCampana: entero(q.get('campana'), null),
    pagina: entero(q.get('pagina'), 1)!,
    tamanoPagina: (TAMANOS as readonly number[]).includes(tamano) ? tamano : 25,
  };
}

/**
 * Listado de colaboradores: pestañas por estatus con totales, búsqueda, filtros por
 * área y campaña, tabla paginada. Los filtros viven en la URL.
 */
@Component({
  selector: 'app-colaboradores-lista',
  imports: [
    PageHeader,
    RouterLink,
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatPaginatorModule,
    MatProgressBarModule,
    MatSelectModule,
  ],
  templateUrl: './colaboradores-lista.html',
  styleUrl: './colaboradores-lista.scss',
})
export class ColaboradoresLista {
  private readonly api = inject(ColaboradoresService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly session = inject(SessionService);
  private readonly catalogos = inject(CatalogosService);

  protected readonly pestanas = PESTANAS;
  protected readonly tamanos = TAMANOS;
  protected readonly estatusLabel = ESTATUS_LABEL;
  protected readonly fechaCorta = fechaCorta;
  protected readonly nombreCompleto = nombreCompleto;
  protected readonly iniciales = iniciales;
  protected readonly puedeDarDeAlta = computed(() => this.session.hasAnyRole(OPERATOR_ROLES));

  protected readonly filtros = toSignal(this.route.queryParamMap.pipe(map(leerFiltros)), { requireSync: true });
  protected readonly areas = toSignal(this.catalogos.listar('areas', false), { initialValue: [] });
  protected readonly campanas = toSignal(this.catalogos.listar('campanas', false), { initialValue: [] });

  protected readonly cargando = signal(true);
  protected readonly error = signal(false);
  protected readonly pagina = signal<Pagina<ColaboradorResumen> | null>(null);
  protected readonly conteo = signal<ConteoColaboradores | null>(null);
  private readonly recargar$ = new Subject<void>();

  protected readonly hayFiltros = computed(() => {
    const f = this.filtros();
    return !!(f.buscar || f.idArea || f.idCampana);
  });

  protected readonly subtitulo = computed(() => {
    const c = this.conteo();
    if (!c) {
      return 'Registro y control de colaboradores.';
    }
    const total = `${numero.format(c.todos)} ${c.todos === 1 ? 'colaborador' : 'colaboradores'}`;
    return c.pendientes > 0 ? `${total} · ${numero.format(c.pendientes)} pendientes de cuenta de red` : total;
  });

  protected readonly buscar = new FormControl('', { nonNullable: true });

  constructor() {
    const destroyRef = inject(DestroyRef);
    this.buscar.setValue(this.filtros().buscar, { emitEvent: false });

    // Búsqueda: espera a que el usuario deje de escribir (300 ms) y regresa a la página 1.
    this.buscar.valueChanges
      .pipe(
        map((v) => v.trim()),
        debounceTime(300),
        distinctUntilChanged(),
        takeUntilDestroyed(destroyRef),
      )
      .subscribe((buscar) => this.navegar({ buscar: buscar || null, pagina: null }));

    // Cada cambio de filtros (URL) o "Reintentar" consulta la API; la última consulta gana.
    combineLatest([this.route.queryParamMap.pipe(map(leerFiltros)), this.recargar$.pipe(startWith(undefined))])
      .pipe(
        switchMap(([filtro]) => {
          this.cargando.set(true);
          this.error.set(false);
          return forkJoin({ pagina: this.api.listar(filtro), conteo: this.api.contar(filtro) }).pipe(
            tap(({ pagina, conteo }) => {
              this.pagina.set(pagina);
              this.conteo.set(conteo);
            }),
            catchError(() => {
              this.error.set(true);
              return of(null);
            }),
            tap(() => this.cargando.set(false)),
          );
        }),
        takeUntilDestroyed(destroyRef),
      )
      .subscribe();
  }

  protected seleccionarEstatus(estatus: EstatusColaborador | null): void {
    this.navegar({ estatus: estatus?.toLowerCase() ?? null, pagina: null });
  }

  protected filtrarArea(idArea: number | null): void {
    this.navegar({ area: idArea, pagina: null });
  }

  protected filtrarCampana(idCampana: number | null): void {
    this.navegar({ campana: idCampana, pagina: null });
  }

  protected cambiarPagina(evento: PageEvent): void {
    this.navegar({
      pagina: evento.pageIndex > 0 ? evento.pageIndex + 1 : null,
      tamano: evento.pageSize !== 25 ? evento.pageSize : null,
    });
  }

  protected limpiarFiltros(): void {
    this.buscar.setValue('', { emitEvent: false });
    this.navegar({ buscar: null, area: null, campana: null, pagina: null });
  }

  protected reintentar(): void {
    this.recargar$.next();
  }

  protected formato(n: number | undefined): string {
    return n === undefined ? '' : numero.format(n);
  }

  private navegar(cambios: Record<string, string | number | null>): void {
    this.router.navigate([], { relativeTo: this.route, queryParams: cambios, queryParamsHandling: 'merge', replaceUrl: true });
  }
}
