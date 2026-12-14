import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { CSRF_HEADER, csrfInterceptor } from './csrf.interceptor';

describe('csrfInterceptor', () => {
  let http: HttpClient;
  let backend: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors([csrfInterceptor])), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('agrega el encabezado en POST a la API', () => {
    http.post('/api/colaboradores', {}).subscribe();
    expect(backend.expectOne('/api/colaboradores').request.headers.get(CSRF_HEADER)).toBe('1');
  });

  it('no lo agrega en GET', () => {
    http.get('/api/colaboradores').subscribe();
    expect(backend.expectOne('/api/colaboradores').request.headers.has(CSRF_HEADER)).toBe(false);
  });

  it('no lo manda a otros sitios', () => {
    http.post('https://otro-sitio.com/api/x', {}).subscribe();
    expect(backend.expectOne('https://otro-sitio.com/api/x').request.headers.has(CSRF_HEADER)).toBe(false);
  });
});
