import { requisitosContrasena } from './cambiar-contrasena-page';

describe('requisitosContrasena', () => {
  const cumple = (usuario: string, nueva: string) =>
    Object.fromEntries(requisitosContrasena(usuario, nueva).map((r) => [r.id, r.cumple]));

  it('marca cada requisito mientras se escribe', () => {
    expect(cumple('admin', '')).toEqual({ longitud: false, combinacion: false, usuario: false });
    expect(cumple('admin', 'Corta1')).toEqual({ longitud: false, combinacion: true, usuario: true });
    expect(cumple('admin', 'SoloLetrasLargas')).toEqual({ longitud: true, combinacion: false, usuario: true });
    expect(cumple('admin', 'MiADMIN2026clave')).toEqual({ longitud: true, combinacion: true, usuario: false });
    expect(cumple('admin', 'Plataforma2026Segura')).toEqual({ longitud: true, combinacion: true, usuario: true });
  });
});
