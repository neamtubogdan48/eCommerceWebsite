import { Component, OnInit, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ValidationErrors, Validators } from '@angular/forms';
import { finalize } from 'rxjs';
import { OrderHistoryOrder } from '../../models/order-history-order.model';
import { UserChangePasswordPayload, UserProfileUpdatePayload } from '../../models/user-profile.model';
import { OrderService } from '../../services/order.service';
import { SeoService } from '../../services/seo.service';
import { UserService } from '../../services/user.service';

const passwordsMatchValidator = (control: AbstractControl): ValidationErrors | null => {
  const newPassword = control.get('newPassword')?.value as string | undefined;
  const confirmPassword = control.get('confirmPassword')?.value as string | undefined;

  if (!newPassword || !confirmPassword) {
    return null;
  }

  return newPassword === confirmPassword ? null : { passwordsMismatch: true };
};

@Component({
  selector: 'app-user-profile',
  templateUrl: './user-profile.component.html',
  styleUrls: ['./user-profile.component.css']
})
// User profile component
export class UserProfileComponent implements OnInit {
  readonly profileForm = this.formBuilder.nonNullable.group({
    firstName: ['', [Validators.required, Validators.minLength(1)]],
    lastName: ['', [Validators.required, Validators.minLength(1)]],
    email: ['', [Validators.required, Validators.email]],
    phoneNumber: ['', [Validators.required, Validators.minLength(1), Validators.pattern(/^\d+$/)]]
  });

  readonly passwordForm = this.formBuilder.nonNullable.group(
    {
      oldPassword: ['', [Validators.required, Validators.minLength(1)]],
      newPassword: ['', [Validators.required, Validators.minLength(1)]],
      confirmPassword: ['', [Validators.required, Validators.minLength(1)]]
    },
    { validators: [passwordsMatchValidator] }
  );

  readonly profileErrorMessage = signal<string | null>(null);
  readonly profileSuccessMessage = signal<string | null>(null);
  readonly passwordErrorMessage = signal<string | null>(null);
  readonly passwordSuccessMessage = signal<string | null>(null);
  readonly isProfileSubmitting = signal(false);
  readonly isPasswordSubmitting = signal(false);
  readonly isLoadingProfile = signal(false);
  readonly profileLoadError = signal<string | null>(null);
  readonly orders = signal<OrderHistoryOrder[]>([]);
  readonly isLoadingOrders = signal(false);
  readonly orderErrorMessage = signal<string | null>(null);
  readonly orderPageNumber = signal(1);
  readonly orderPageSize = 10;
  readonly orderTotalItems = signal(0);
  readonly expandedOrders = signal<number[]>([]);

  // Initializes a new instance of user profile component
  constructor(
    private readonly formBuilder: FormBuilder,
    private readonly userService: UserService,
    private readonly orderService: OrderService,
    readonly seoService: SeoService
  ) {}

  // Loads profile data on init
  ngOnInit(): void {
    this.loadProfile();
    this.loadOrders();
  }

  // Loads the user profile and populates the form
  private loadProfile(): void {
    this.isLoadingProfile.set(true);
    this.profileLoadError.set(null);
    this.userService.getProfile().subscribe({
      next: profile => {
        this.profileForm.patchValue({
          firstName: profile.FirstName,
          lastName: profile.LastName,
          email: profile.Email,
          phoneNumber: profile.PhoneNumber
        });
        this.isLoadingProfile.set(false);
      },
      error: () => {
        this.profileLoadError.set('Failed to load profile');
        this.isLoadingProfile.set(false);
      }
    });
  }

  // Handles profile update submission
  submitProfile(): void {
    this.profileErrorMessage.set(null);
    this.profileSuccessMessage.set(null);

    if (this.profileForm.invalid) {
      this.profileForm.markAllAsTouched();
      return;
    }

    const { firstName, lastName, email, phoneNumber } = this.profileForm.getRawValue();
    if (!firstName || !lastName || !email || !phoneNumber) {
      return;
    }

    // Send the payload expected by the API
    const payload: UserProfileUpdatePayload = {
      FirstName: firstName,
      LastName: lastName,
      Email: email,
      PhoneNumber: phoneNumber
    };

    this.isProfileSubmitting.set(true);
    this.userService
      .updateProfile(payload)
      .pipe(finalize(() => this.isProfileSubmitting.set(false)))
      .subscribe({
        next: response => {
          this.profileSuccessMessage.set('Profile updated');
          this.profileForm.patchValue({
            firstName: response.FirstName,
            lastName: response.LastName,
            email: response.Email,
            phoneNumber: response.PhoneNumber
          });
        },
        error: error => {
          if (error?.status === 400 && error?.error?.error === 'Email already in use.') {
            this.profileErrorMessage.set('Email already in use');
            return;
          }

          this.profileErrorMessage.set('Profile update failed');
        }
      });
  }

  // Handles password change submission
  changePassword(): void {
    this.passwordErrorMessage.set(null);
    this.passwordSuccessMessage.set(null);

    if (this.passwordForm.invalid) {
      this.passwordForm.markAllAsTouched();
      return;
    }

    if (this.passwordForm.hasError('passwordsMismatch')) {
      this.passwordForm.controls.confirmPassword.markAsTouched();
      return;
    }

    const { oldPassword, newPassword, confirmPassword } = this.passwordForm.getRawValue();
    if (!oldPassword || !newPassword || !confirmPassword) {
      return;
    }

    const payload: UserChangePasswordPayload = {
      OldPassword: oldPassword,
      NewPassword: newPassword
    };

    this.isPasswordSubmitting.set(true);
    this.userService
      .changePassword(payload)
      .pipe(finalize(() => this.isPasswordSubmitting.set(false)))
      .subscribe({
        next: () => {
          this.passwordSuccessMessage.set('Password changed');
          this.passwordForm.reset({
            oldPassword: '',
            newPassword: '',
            confirmPassword: ''
          });
        },
        error: error => {
          if (error?.status === 400 && error?.error?.error === 'Old password is incorrect.') {
            this.passwordErrorMessage.set('Old password is incorrect');
            return;
          }

          this.passwordErrorMessage.set('Password change failed');
        }
      });
  }

  // Loads the order history
  private loadOrders(): void {
    this.isLoadingOrders.set(true);
    this.orderErrorMessage.set(null);

    this.orderService
      .getMyOrdersWithCount(this.orderPageNumber(), this.orderPageSize)
      .pipe(finalize(() => this.isLoadingOrders.set(false)))
      .subscribe({
        next: result => {
          this.orders.set(result.data ?? []);
          this.orderTotalItems.set(result.totalCount);
        },
        error: () => {
          this.orderErrorMessage.set('Failed to load order history');
          this.orders.set([]);
          this.orderTotalItems.set(0);
        }
      });
  }

  // Handles page changes in order history
  onOrderPageChanged(pageNumber: number): void {
    this.orderPageNumber.set(pageNumber);
    this.loadOrders();
  }

  // Toggles the visibility of the items table for a single order
  toggleOrderExpand(orderId: number): void {
    const expanded = this.expandedOrders();
    const index = expanded.indexOf(orderId);

    if (index >= 0) {
      const next = [...expanded];
      next.splice(index, 1);
      this.expandedOrders.set(next);
      return;
    }

    this.expandedOrders.set([...expanded, orderId]);
  }

  // Checks whether an order row is expanded
  isOrderExpanded(orderId: number): boolean {
    return this.expandedOrders().includes(orderId);
  }

  // Calculates the subtotal of the order items before promo code discount
  getOrderItemsSubtotal(order: OrderHistoryOrder): number {
    return (order.Items ?? []).reduce((sum, item) => sum + this.getItemTotal(item), 0);
  }

  // Calculates the order discount amount from order totals
  getOrderDiscountAmount(order: OrderHistoryOrder): number {
    if (!order.PromoCodeApplied) {
      return 0;
    }

    const subtotalAfterPromo = order.TotalAmount - order.ShippingCost;
    const discount = this.getOrderItemsSubtotal(order) - subtotalAfterPromo;
    return Math.max(discount, 0);
  }

  // Computes the total for a single order item
  private getItemTotal(item: { UnitPriceAtPurchase: number; Quantity: number }): number {
    return item.UnitPriceAtPurchase * item.Quantity;
  }
}
