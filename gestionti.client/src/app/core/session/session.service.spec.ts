import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { rutaSegura } from './session.guards';
import { SessionService } from './session.service';

describe('SessionService', () => {
  let service: SessionService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(SessionService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('carga la sesión y deriva nombre, iniciales y rol', () => {
    service.load().subscribe();
    http.expectOne('/api/session').flush({
      userName: 'sbasilio',
      nombreCompleto: 'Saúl Basilio',
      roles: ['Technician'],
      debeCambiarContrasena: false,
    });

    expect(service.accountName()).toBe('sbasilio');
    expect(service.displayName()).toBe('Saúl Basilio');
    expect(service.initials()).toBe('SB');
    expect(service.roleLabel()).toBe('Técnico de TI');
  });

  it('muestra el rol de mayor nivel cuando tiene varios', () => {
    service.load().subscribe();
    http.expectOne('/api/session').flush({ userName: 'jperez', nombreCompleto: 'Juan Pérez', roles: ['ReadOnly', 'Admin'], debeCambiarContrasena: false });

    expect(service.roleLabel()).toBe('Administrador de TI');
  });

  it('login guarda la sesión y logout la borra', () => {
    service.login('admin', 'secreta').subscribe();
    const req = http.expectOne('/api/auth/login');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ usuario: 'admin', contrasena: 'secreta' });
    req.flush({ userName: 'admin', nombreCompleto: 'Administrador inicial', roles: [], debeCambiarContrasena: true });

    expect(service.debeCambiarContrasena()).toBe(true);
    expect(service.initials()).toBe('AI');

    service.logout().subscribe();
    http.expectOne('/api/auth/logout').flush(null);
    expect(service.session()).toBeNull();
  });

  it('hasAnyRole respeta los roles de la sesión', () => {
    service.load().subscribe();
    http.expectOne('/api/session').flush({ userName: 'rsalinas', nombreCompleto: 'R S', roles: ['ReadOnly'], debeCambiarContrasena: false });

    expect(service.hasAnyRole(['ReadOnly'])).toBe(true);
    expect(service.hasAnyRole(['Admin', 'Technician'])).toBe(false);
  });
});

describe('rutaSegura', () => {
  it('solo acepta rutas internas (evita redirecciones a otros sitios)', () => {
    expect(rutaSegura('/usuarios?estatus=ACTIVO')).toBe('/usuarios?estatus=ACTIVO');
    expect(rutaSegura('https://malicioso.com')).toBe('/');
    expect(rutaSegura('//malicioso.com')).toBe('/');
    expect(rutaSegura('/\\malicioso.com')).toBe('/');
    expect(rutaSegura(null)).toBe('/');
  });
});
