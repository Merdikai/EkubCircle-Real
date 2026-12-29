import { HttpInterceptorFn, HttpErrorResponse } from '@angular/common/http';
import { inject, Injector } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { AuthService } from '../services/auth.service';

const STORAGE_KEY = 'ekub_auth_session';

export const jwtInterceptor: HttpInterceptorFn = (req, next) => {
  const router = inject(Router);
  const injector = inject(Injector);
  let hasToken = false;

  if (req.url.startsWith('/api')) {
    try {
      const stored = localStorage.getItem(STORAGE_KEY);
      if (stored) {
        const session = JSON.parse(stored);
        const expired = session?.expiresAt && Date.parse(session.expiresAt) <= Date.now();
        if (session?.token && !expired) {
          hasToken = true;
          req = req.clone({
            setHeaders: {
              Authorization: `Bearer ${session.token}`
            }
          });
        }
      }
    } catch {
      // Fallback if localStorage is inaccessible
    }
  }

  return next(req).pipe(
    catchError((err: unknown) => {
      if (
        err instanceof HttpErrorResponse &&
        err.status === 401 &&
        hasToken &&
        !req.url.includes('/api/auth/login') &&
        !req.url.includes('/api/auth/register')
      ) {
        try {
          injector.get(AuthService).logout();
        } catch {
          try {
            localStorage.removeItem(STORAGE_KEY);
          } catch {}
          if (!router.url.startsWith('/login')) {
            router.navigate(['/login'], { queryParams: { reason: 'expired' } });
          }
        }
      }
      return throwError(() => err);
    })
  );
};
