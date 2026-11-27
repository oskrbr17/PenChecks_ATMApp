import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ApiError, apiErrorInterceptor } from './api-error.interceptor';

describe('apiErrorInterceptor', () => {
  let http: HttpClient;
  let controller: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors([apiErrorInterceptor])), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpClient);
    controller = TestBed.inject(HttpTestingController);
  });

  afterEach(() => controller.verify());

  it('maps problem details to an ApiError carrying detail, code and status', (done) => {
    http.get('/x').subscribe({
      error: (error: unknown) => {
        expect(error instanceof ApiError).toBeTrue();
        const apiError = error as ApiError;
        expect(apiError.message).toBe('Insufficient funds.');
        expect(apiError.code).toBe('insufficient_funds');
        expect(apiError.status).toBe(422);
        done();
      },
    });

    controller
      .expectOne('/x')
      .flush({ detail: 'Insufficient funds.', code: 'insufficient_funds' }, { status: 422, statusText: 'Unprocessable Entity' });
  });

  it('reports an unreachable server with a friendly message', (done) => {
    http.get('/x').subscribe({
      error: (error: unknown) => {
        expect((error as ApiError).message).toContain('Cannot reach the server');
        done();
      },
    });

    controller.expectOne('/x').error(new ProgressEvent('error'));
  });
});
