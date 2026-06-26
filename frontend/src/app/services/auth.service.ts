import { Injectable, computed, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';
import { AuthResponseDto } from '../models/auth-response.model';

// Manages JWT storage and authentication signals
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly authUrl = '/api/auth';
  private readonly tokenKey = 'auth_token';
  private readonly token = signal<string | null>(this.readStoredToken());
  readonly userRole = computed(() => this.getRoleFromToken(this.token()));
  readonly isLoggedIn = computed(() => this.hasValidToken(this.token()));

  // Initializes a new instance of auth service
  constructor(private readonly http: HttpClient) {}

  // Stores JWT and updates auth signals
  setToken(token: string): void {
    const normalized = token.trim();
    if (!normalized) {
      this.clearToken();
      return;
    }

    // Reject malformed or expired tokens
    if (!this.hasValidToken(normalized)) {
      this.clearToken();
      return;
    }

    this.token.set(normalized);

    if (this.canUseStorage()) {
      localStorage.setItem(this.tokenKey, normalized);
    }
  }

  // Clears JWT and auth signals
  clearToken(): void {
    this.token.set(null);

    if (this.canUseStorage()) {
      localStorage.removeItem(this.tokenKey);
    }
  }

  // Logs out and clears the JWT for test purposes
  logout(): void {
    this.clearToken();
  }

  // Returns the current JWT
  getToken(): string | null {
    const current = this.token();
    if (!this.hasValidToken(current)) {
      this.clearToken();
      return null;
    }

    return current;
  }

  // Logs in and stores the JWT
  login(email: string, password: string): Observable<AuthResponseDto> {
    const payload = { Email: email, Password: password };
    return this.http.post<AuthResponseDto>(`${this.authUrl}/login`, payload).pipe(
      tap(response => this.setToken(response.AccessToken))
    );
  }

  // Registers and stores the JWT
  register(firstName: string, lastName: string, email: string, password: string, phoneNumber: string): Observable<AuthResponseDto> {
    const payload = { FirstName: firstName, LastName: lastName, Email: email, Password: password, PhoneNumber: phoneNumber };
    return this.http.post<AuthResponseDto>(`${this.authUrl}/register`, payload).pipe(
      tap(response => this.setToken(response.AccessToken))
    );
  }

  // Reads the JWT from storage
  private readStoredToken(): string | null {
    if (!this.canUseStorage()) {
      return null;
    }

    const stored = localStorage.getItem(this.tokenKey);
    if (!stored) {
      return null;
    }

    const normalized = stored.trim();
    if (normalized.length === 0 || !this.hasValidToken(normalized)) {
      localStorage.removeItem(this.tokenKey);
      return null;
    }

    return normalized;
  }

  // Extracts the role from the JWT payload
  private getRoleFromToken(token: string | null): string | null {
    if (!token || !this.hasValidToken(token)) {
      return null;
    }

    const payload = this.parseJwtPayload(token);
    if (!payload) {
      return null;
    }

    const role = this.readRoleValue(payload['role']);
    if (role) {
      return role;
    }

    return this.readRoleValue(payload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role']);
  }

  // Parses the JWT payload into an object
  private parseJwtPayload(token: string): Record<string, unknown> | null {
    const parts = token.split('.');
    if (parts.length !== 3) {
      return null;
    }

    // Base64url decode with padding
    const normalized = parts[1].replaceAll('-', '+').replaceAll('_', '/');
    const padded = normalized.padEnd(Math.ceil(normalized.length / 4) * 4, '=');

    try {
      const decoded = atob(padded);
      const parsed = JSON.parse(decoded) as unknown;
      if (!parsed || typeof parsed !== 'object') {
        return null;
      }

      return parsed as Record<string, unknown>;
    } catch {
      return null;
    }
  }

  // Reads a role value from a claim
  private readRoleValue(value: unknown): string | null {
    if (typeof value === 'string') {
      return value;
    }

    if (Array.isArray(value) && value.length > 0 && typeof value[0] === 'string') {
      return value[0];
    }

    return null;
  }

  // Checks whether the JWT is structurally valid and not expired
  private hasValidToken(token: string | null): boolean {
    if (!token) {
      return false;
    }

    const payload = this.parseJwtPayload(token);
    if (!payload) {
      return false;
    }

    const exp = payload['exp'];
    if (typeof exp !== 'number') {
      return false;
    }

    return Date.now() < exp * 1000;
  }

  // Checks if localStorage is available
  private canUseStorage(): boolean {
    return typeof localStorage !== 'undefined';
  }
}
