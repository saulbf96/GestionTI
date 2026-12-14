import { fechaCorta, iniciales, nombreCompleto } from './colaboradores.models';

describe('colaboradores.models', () => {
  it('muestra la fecha sin correrla por la zona horaria', () => {
    expect(fechaCorta('2026-11-01')).toBe('01/11/2026');
    expect(fechaCorta(null)).toBe('—');
  });

  it('arma nombre completo e iniciales', () => {
    const c = { nombres: 'María', apellidoPaterno: 'López', apellidoMaterno: null };
    expect(nombreCompleto(c)).toBe('María López');
    expect(iniciales(c)).toBe('ML');
  });
});
