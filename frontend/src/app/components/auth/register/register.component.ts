import { Component, signal } from '@angular/core';
import { FormBuilder, Validators } from '@angular/forms';
import { finalize } from 'rxjs';
import { AuthService } from '../../../services/auth.service';
import { Router } from '@angular/router';

@Component({
  selector: 'app-register',
  templateUrl: './register.component.html',
  styleUrls: ['./register.component.css']
})
// Register component
export class RegisterComponent {
  readonly form = this.formBuilder.group({
    firstName: ['', [Validators.required, Validators.minLength(1)]],
    lastName: ['', [Validators.required, Validators.minLength(1)]],
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(8)]],
    phoneNumber: ['', [Validators.required, Validators.minLength(1), Validators.pattern(/^\d+$/)]]
  });
  readonly errorMessage = signal<string | null>(null);
  readonly isSubmitting = signal(false);

  // Initializes a new instance of register component
  constructor(
    private readonly formBuilder: FormBuilder,
    private readonly authService: AuthService,
    private readonly router: Router
  ) {}

  // Handles registration submission
  submit(): void {
    this.errorMessage.set(null);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { firstName, lastName, email, password, phoneNumber } = this.form.getRawValue();
    if (!firstName || !lastName || !email || !password || !phoneNumber) {
      return;
    }

    this.isSubmitting.set(true);
    this.authService
      .register(firstName, lastName, email, password, phoneNumber)
      .pipe(finalize(() => this.isSubmitting.set(false)))
      .subscribe({
        next: () => this.router.navigateByUrl('/'),
        error: () => this.errorMessage.set('Registration failed')
      });
  }
}
