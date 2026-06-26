import { Injectable } from '@angular/core';
import { HttpEvent, HttpHandler, HttpInterceptor, HttpRequest, HttpErrorResponse } from '@angular/common/http';
import { Observable, throwError, catchError } from 'rxjs';
import { Router } from '@angular/router';
import { AuthService } from '../services/auth.service';

// Adds the Bearer token to outgoing requests and handles 401 unauthorized responses
@Injectable()
export class AuthInterceptor implements HttpInterceptor {
  constructor(private readonly authService: AuthService, private readonly router: Router) {}

  // Intercepts requests to attach the Authorization header and responses to handle token expiration
  intercept(request: HttpRequest<unknown>, next: HttpHandler): Observable<HttpEvent<unknown>> {
    const token = this.authService.getToken();
    if (!token) {
      return next.handle(request).pipe(
        catchError((error: HttpErrorResponse) => this.handleHttpError(error))
      );
    }

    // Clone the request so the bearer header is added without modifying the original
    const authRequest = request.clone({
      setHeaders: {
        Authorization: `Bearer ${token}`
      }
    });

    return next.handle(authRequest).pipe(
      catchError((error: HttpErrorResponse) => this.handleHttpError(error))
    );
  }

  // Handles HTTP errors, specifically 401 Unauthorized (token expired)
  private handleHttpError(error: HttpErrorResponse): Observable<never> {
    if (error.status === 401) {
      // Expired credentials are cleared before redirecting to login
      this.authService.logout();
      this.router.navigate(['/login']);
    }

    return throwError(() => error);
  }
}
