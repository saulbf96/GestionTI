import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import {
  AltaColaborador,
  ColaboradorFicha,
  ColaboradorResumen,
  ConteoColaboradores,
  FiltroColaboradores,
  Pagina,
  ValidacionCampo,
} from './colaboradores.models';

/** Llamadas a /api/colaboradores. */
@Injectable({ providedIn: 'root' })
export class ColaboradoresService {
  private readonly http = inject(HttpClient);

  listar(filtro: FiltroColaboradores): Observable<Pagina<ColaboradorResumen>> {
    let params = this.params(filtro).set('pagina', filtro.pagina).set('tamanoPagina', filtro.tamanoPagina);
    if (filtro.estatus) {
      params = params.set('estatus', filtro.estatus);
    }
    return this.http.get<Pagina<ColaboradorResumen>>('/api/colaboradores', { params });
  }

  /** Totales por estatus para las pestañas (mismos filtros, sin estatus). */
  contar(filtro: FiltroColaboradores): Observable<ConteoColaboradores> {
    return this.http.get<ConteoColaboradores>('/api/colaboradores/conteos', { params: this.params(filtro) });
  }

  /** Búsqueda corta para autocompletar (p. ej. jefe directo). */
  buscar(texto: string, tamano = 8): Observable<Pagina<ColaboradorResumen>> {
    return this.http.get<Pagina<ColaboradorResumen>>('/api/colaboradores', {
      params: new HttpParams().set('buscar', texto).set('tamanoPagina', tamano),
    });
  }

  obtener(id: number): Observable<ColaboradorFicha> {
    return this.http.get<ColaboradorFicha>(`/api/colaboradores/${id}`);
  }

  /** Revisa No. de empleado y/o correo mientras se captura. */
  validar(datos: { noEmpleado?: string; correo?: string; id?: number }): Observable<ValidacionCampo[]> {
    let params = new HttpParams();
    if (datos.noEmpleado) {
      params = params.set('noEmpleado', datos.noEmpleado);
    }
    if (datos.correo) {
      params = params.set('correo', datos.correo);
    }
    if (datos.id) {
      params = params.set('id', datos.id);
    }
    return this.http.get<ValidacionCampo[]>('/api/colaboradores/validar', { params });
  }

  crear(alta: AltaColaborador): Observable<ColaboradorFicha> {
    return this.http.post<ColaboradorFicha>('/api/colaboradores', alta);
  }

  private params(filtro: FiltroColaboradores): HttpParams {
    let params = new HttpParams();
    if (filtro.buscar) {
      params = params.set('buscar', filtro.buscar);
    }
    if (filtro.idArea) {
      params = params.set('idArea', filtro.idArea);
    }
    if (filtro.idCampana) {
      params = params.set('idCampana', filtro.idCampana);
    }
    return params;
  }
}
