import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable, shareReplay } from 'rxjs';

/** Registro de un catálogo (GET /api/catalogos/{ruta}). */
export interface CatalogoItem {
  id: number;
  clave: string;
  nombre: string;
  tipoUbicacion: string | null;
  activo: boolean;
}

export type RutaCatalogo =
  | 'areas'
  | 'campanas'
  | 'puestos'
  | 'tipos-usuario'
  | 'tipos-equipo'
  | 'marcas'
  | 'ubicaciones'
  | 'estatus-equipo';

/**
 * Catálogos para combos y filtros. Se piden una sola vez por sesión y se comparten
 * entre pantallas (cambian muy poco).
 */
@Injectable({ providedIn: 'root' })
export class CatalogosService {
  private readonly http = inject(HttpClient);
  private readonly cache = new Map<string, Observable<CatalogoItem[]>>();

  /** soloActivos = true para capturar; false para filtrar (incluye inactivos). */
  listar(ruta: RutaCatalogo, soloActivos = true): Observable<CatalogoItem[]> {
    const llave = `${ruta}|${soloActivos}`;
    let consulta = this.cache.get(llave);
    if (!consulta) {
      consulta = this.http
        .get<CatalogoItem[]>(`/api/catalogos/${ruta}`, { params: new HttpParams().set('soloActivos', soloActivos) })
        .pipe(shareReplay({ bufferSize: 1, refCount: false }));
      this.cache.set(llave, consulta);
    }
    return consulta;
  }
}
