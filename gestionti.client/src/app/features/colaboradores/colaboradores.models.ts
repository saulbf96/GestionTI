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
