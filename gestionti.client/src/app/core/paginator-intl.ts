import { Injectable } from '@angular/core';
import { MatPaginatorIntl } from '@angular/material/paginator';

const numero = new Intl.NumberFormat('es-MX');

/** Textos del paginador en español: "1–25 de 1,428". */
@Injectable()
export class PaginatorIntlEs extends MatPaginatorIntl {
  override itemsPerPageLabel = 'Filas por página';
  override nextPageLabel = 'Página siguiente';
  override previousPageLabel = 'Página anterior';
  override firstPageLabel = 'Primera página';
  override lastPageLabel = 'Última página';

  override getRangeLabel = (page: number, pageSize: number, length: number): string => {
    if (length === 0) {
      return '0 de 0';
    }
    const inicio = page * pageSize + 1;
    const fin = Math.min(inicio + pageSize - 1, length);
    return `${numero.format(inicio)}–${numero.format(fin)} de ${numero.format(length)}`;
  };
}
