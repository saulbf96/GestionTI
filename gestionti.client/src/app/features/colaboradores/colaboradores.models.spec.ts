import { fechaCorta, iniciales, nombreCompleto, sumarDias, usuarioSugerido } from './colaboradores.models';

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

describe('usuarioSugerido', () => {
  it('usa la inicial del primer nombre y el apellido paterno, sin acentos', () => {
    expect(usuarioSugerido('Luis Alberto', 'Ramírez')).toBe('lramirez');
    expect(usuarioSugerido('Ángel', 'Núñez de la O')).toBe('anunezdelao');
  });

  it('regresa vacío si falta el nombre o el apellido', () => {
    expect(usuarioSugerido('', 'López')).toBe('');
    expect(usuarioSugerido('María', '  ')).toBe('');
  });

  it('respeta el límite de 20 caracteres de Active Directory', () => {
    expect(usuarioSugerido('Juan', 'Abcdefghijklmnopqrstuvwxyz').length).toBe(20);
  });
});

describe('sumarDias', () => {
  it('cruza meses y años', () => {
    expect(sumarDias('2026-12-14', 90)).toBe('2027-03-14');
    expect(sumarDias('2026-02-28', 1)).toBe('2026-03-01');
  });
});
