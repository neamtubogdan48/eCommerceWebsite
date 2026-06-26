import { Injectable } from '@angular/core';
import { CanActivate, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';

// Guards routes that require admin role
@Injectable({ providedIn: 'root' })
export class AdminGuard implements CanActivate {
  // Initializes a new instance of admin guard
  constructor(private readonly authService: AuthService, private readonly router: Router) {}

  canActivate(): boolean {
    if (this.authService.userRole() === 'Admin') {
      return true;
    }

    this.router.navigateByUrl('/');
    return false;
  }
}
