import { Injectable } from '@angular/core';
import { CanActivate, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';

// Guards routes that require authentication
@Injectable({ providedIn: 'root' })
export class AuthGuard implements CanActivate {
  // Initializes a new instance of auth guard
  constructor(private readonly authService: AuthService, private readonly router: Router) {}

  // Allows route activation for logged-in users, otherwise redirects to login page
  canActivate(): boolean {
    if (this.authService.isLoggedIn()) {
      return true;
    }

    this.router.navigateByUrl('/login');
    return false;
  }
}
