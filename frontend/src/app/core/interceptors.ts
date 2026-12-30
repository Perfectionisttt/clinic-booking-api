import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { AuthService } from './auth.service';
import { ProblemDetails } from './models';

/** Attaches the JWT to every outgoing request (when logged in). */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const token = inject(AuthService).token;
  return next(token ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : req);
};

/** On 401 the session is dead: log out and send the user to login (keeping returnUrl). */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  return next(req).pipe(catchError((err: HttpErrorResponse) => {
    if (err.status === 401 && auth.isLoggedIn()) {
      auth.logout();
      void router.navigate(['/login'], { queryParams: { returnUrl: router.url } });
    }
    return throwError(() => err);
  }));
};

/** Extracts a human-readable message from an API ProblemDetails error. */
export function apiErrorMessage(err: unknown, fallback = 'Something went wrong. Please try again.'): string {
  const httpErr = err as HttpErrorResponse;
  const problem = httpErr?.error as ProblemDetails | undefined;
  if (problem?.detail) return problem.detail;
  if (httpErr?.status === 0) return 'Cannot reach the server. Is the API running?';
  return fallback;
}
