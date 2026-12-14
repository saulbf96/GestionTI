import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ColaboradorResumen, ConteoColaboradores, FiltroColaboradores, Pagina } from './colaboradores.models';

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
