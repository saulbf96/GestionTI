/** Estatus del colaborador (igual que en la API). */
export type EstatusColaborador = 'PENDIENTE' | 'ACTIVO' | 'INACTIVO';

export const ESTATUS_LABEL: Record<EstatusColaborador, string> = {
  ACTIVO: 'Activo',
  PENDIENTE: 'Pendiente',
  INACTIVO: 'Inactivo',
};

/** Fila del listado (GET /api/colaboradores). */
export interface ColaboradorResumen {
  id: number;
  noEmpleado: string;
  nombres: string;
  apellidoPaterno: string;
  apellidoMaterno: string | null;
  correo: string | null;
  /** yyyy-MM-dd */
  fechaIngreso: string;
  estatus: EstatusColaborador;
  usuarioAD: string | null;
  area: string;
  campana: string;
  puesto: string;
  tipoUsuario: string;
}

export interface Pagina<T> {
  items: T[];
  total: number;
  numeroPagina: number;
  tamanoPagina: number;
}

/** GET /api/colaboradores/conteos */
export interface ConteoColaboradores {
  todos: number;
  activos: number;
  pendientes: number;
  inactivos: number;
}

/** Filtros del listado; viven en la URL para poder compartirla o regresar con "atrás". */
export interface FiltroColaboradores {
  buscar: string;
  estatus: EstatusColaborador | null;
  idArea: number | null;
  idCampana: number | null;
  pagina: number;
  tamanoPagina: number;
}

/** "2026-11-24" → "24/11/2026" (sin pasar por Date para no correr el día por la zona horaria). */
export function fechaCorta(fecha: string | null | undefined): string {
  if (!fecha) {
    return '—';
  }
  const [anio, mes, dia] = fecha.slice(0, 10).split('-');
  return `${dia}/${mes}/${anio}`;
}

export function nombreCompleto(c: Pick<ColaboradorResumen, 'nombres' | 'apellidoPaterno' | 'apellidoMaterno'>): string {
  return [c.nombres, c.apellidoPaterno, c.apellidoMaterno].filter(Boolean).join(' ');
}

export function iniciales(c: Pick<ColaboradorResumen, 'nombres' | 'apellidoPaterno'>): string {
  return `${c.nombres.charAt(0)}${c.apellidoPaterno.charAt(0)}`.toUpperCase();
}

/** Ficha completa (GET /api/colaboradores/{id}, y respuesta del alta). Fechas de auditoría en UTC. */
export interface ColaboradorFicha extends ColaboradorResumen {
  idArea: number;
  idCampana: number;
  idPuesto: number;
  idTipoUsuario: number;
  idJefeDirecto: number | null;
  jefeDirecto: string | null;
  creadoPor: string;
  fechaCreacion: string;
  modificadoPor: string | null;
  fechaModificacion: string | null;
}

/** Cuerpo de POST /api/colaboradores. */
export interface AltaColaborador {
  noEmpleado: string;
  nombres: string;
  apellidoPaterno: string;
  apellidoMaterno: string | null;
  correo: string | null;
  /** yyyy-MM-dd */
  fechaIngreso: string;
  idArea: number;
  idCampana: number;
  idPuesto: number;
  idTipoUsuario: number;
  idJefeDirecto: number | null;
}

/** Resultado de GET /api/colaboradores/validar. */
export interface ValidacionCampo {
  campo: string;
  mensaje: string;
}

/** Error de la API (ProblemDetails / ValidationProblemDetails). */
export interface ProblemaApi {
  title?: string;
  detail?: string;
  status?: number;
  traceId?: string;
  /** Errores por campo (camelCase); la llave "" son errores generales. */
  errors?: Record<string, string[]>;
}

/**
 * Usuario de red sugerido: inicial del primer nombre + apellido paterno, sin acentos ni
 * espacios, en minúsculas, máx. 20 caracteres (límite de Active Directory).
 * "Luis Alberto" "Ramírez" → "lramirez". Se confirma al crear la cuenta.
 */
export function usuarioSugerido(nombres: string, apellidoPaterno: string): string {
  const limpiar = (s: string) =>
    s
      .normalize('NFD')
      .replace(/\p{Diacritic}/gu, '')
      .toLowerCase()
      .replace(/[^a-z0-9]/g, '');
  const inicial = limpiar(nombres.trim().split(/\s+/)[0] ?? '').charAt(0);
  const apellido = limpiar(apellidoPaterno);
  return inicial && apellido ? `${inicial}${apellido}`.slice(0, 20) : '';
}

/** Hoy en formato yyyy-MM-dd según el reloj del equipo (sin desfase de zona horaria). */
export function hoyIso(): string {
  const d = new Date();
  const dosDigitos = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${dosDigitos(d.getMonth() + 1)}-${dosDigitos(d.getDate())}`;
}

/** Suma días a una fecha yyyy-MM-dd. */
export function sumarDias(fechaIso: string, dias: number): string {
  const [a, m, d] = fechaIso.split('-').map(Number);
  const fecha = new Date(a, m - 1, d + dias);
  const dosDigitos = (n: number) => String(n).padStart(2, '0');
  return `${fecha.getFullYear()}-${dosDigitos(fecha.getMonth() + 1)}-${dosDigitos(fecha.getDate())}`;
}
