import { Component, computed, signal, OnInit } from '@angular/core';
import { FormBuilder, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { CartService } from '../../services/cart.service';
import { CheckoutFlowService } from '../../services/checkout-flow.service';
import { UserService } from '../../services/user.service';
import { AuthService } from '../../services/auth.service';

@Component({
  selector: 'app-checkout',
  templateUrl: './checkout.component.html',
  styleUrls: ['./checkout.component.css']
})
// Checkout component
export class CheckoutComponent implements OnInit {
  readonly form = this.formBuilder.group({
    // Contact information
    firstName: ['', [Validators.required, Validators.minLength(1)]],
    lastName: ['', [Validators.required, Validators.minLength(1)]],
    phoneNumber: ['', [Validators.required, Validators.minLength(1), Validators.maxLength(20), Validators.pattern(/^\d+$/)]],

    // Shipping (split fields) + payment
    addressLine1: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(200)]],
    addressLine2: ['', [Validators.maxLength(200)]],
    city: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(100)]],
    zipcode: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(20)]],
    paymentMethod: ['Cash', Validators.required],
    cardholderName: ['', [Validators.minLength(3)]],
    cardNumber: ['', [Validators.pattern(/^(\d{4}\s?){4}$/)]],
    expiry: ['', [Validators.pattern(/^\d{2}\/\d{2}$/)]],
    cvv: ['', [Validators.pattern(/^\d{3,4}$/)]]
  });
  
  readonly isSubmitting = signal(false);
  readonly errorMessage = signal<string | null>(null);

  // Get total cart count
  readonly cartCount = computed(() =>
    this.cartService.cartSignal().reduce((sum, item) => sum + item.Quantity, 0)
  );
  readonly isCartEmpty = computed(() => this.cartCount() === 0);
  get isCardPayment(): boolean {
    return this.form.controls.paymentMethod.value === 'Card';
  }

  // Initializes a new instance of checkout component
  constructor(
    private readonly formBuilder: FormBuilder,
    private readonly cartService: CartService,
    private readonly checkoutFlowService: CheckoutFlowService,
    private readonly router: Router,
    private readonly userService: UserService,
    private readonly authService: AuthService
  ) {}

  // Loads cart data on init
  ngOnInit(): void {
    this.cartService.loadCart().subscribe();
  }

  // Fills contact fields with user profile details
  useMyAccountDetails(): void {
    if (!this.authService.isLoggedIn()) {
      return;
    }

    // Pull the current profile once so checkout and account data stay aligned
    this.userService.getProfile().subscribe({
      next: profile => {
        this.form.patchValue({
          firstName: profile.FirstName,
          lastName: profile.LastName,
          phoneNumber: profile.PhoneNumber ?? ''
        });
      }
    });
  }

  // Submits the order
  submit(): void {
    this.errorMessage.set(null);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();
    const line1 = (raw.addressLine1 ?? '').toString().trim();
    const line2 = (raw.addressLine2 ?? '').toString().trim();
    const city = (raw.city ?? '').toString().trim();
    const zipcode = (raw.zipcode ?? '').toString().trim();
    const paymentMethod = (raw.paymentMethod ?? 'Cash').toString();

    if (!line1 || !city || !zipcode) {
      this.form.markAllAsTouched();
      return;
    }

    // Build concatenated address: [Line1], [Line2], [Zipcode], [City]
    const parts: string[] = line2
      ? [line1, line2, zipcode, city]
      : [line1, zipcode, city];

    const address = parts.join(', ');

    const customerName = `${(raw.firstName ?? '').toString().trim()} ${(raw.lastName ?? '').toString().trim()}`.trim();
    const customerPhone = (raw.phoneNumber ?? '').toString().trim();

    if (!customerName || !customerPhone) {
      this.form.markAllAsTouched();
      return;
    }

    if (paymentMethod === 'Card') {
      const cardholderName = (raw.cardholderName ?? '').toString().trim();
      const cardNumber = (raw.cardNumber ?? '').toString().trim();
      const expiry = (raw.expiry ?? '').toString().trim();
      const cvv = (raw.cvv ?? '').toString().trim();

      if (!cardholderName || !cardNumber || !expiry || !cvv) {
        this.form.controls.cardholderName.markAsTouched();
        this.form.controls.cardNumber.markAsTouched();
        this.form.controls.expiry.markAsTouched();
        this.form.controls.cvv.markAsTouched();
        this.errorMessage.set('Please fill all card details');
        return;
      }

      if (cardNumber.replaceAll(/\s/g, '').length !== 16 || !/^\d{2}\/\d{2}$/.test(expiry) || !/^\d{3,4}$/.test(cvv)) {
        this.form.controls.cardNumber.markAsTouched();
        this.form.controls.expiry.markAsTouched();
        this.form.controls.cvv.markAsTouched();
        this.errorMessage.set('Card details are invalid');
        return;
      }

      if (this.isExpiryInPast(expiry)) {
        this.form.controls.expiry.markAsTouched();
        this.errorMessage.set('Card expiry date is in the past');
        return;
      }
    }

    this.checkoutFlowService.setDraft({
      shippingAddress: address,
      customerName,
      customerPhone,
      paymentMethod: paymentMethod === 'Card' ? 'Card' : 'Cash',
      promoCode: this.cartService.getPromoCode()
    });

    this.router.navigateByUrl('/checkout/confirm');
  }

  // Formats card number input
  formatCardNumber(event: Event): void {
    const target = event.target as HTMLInputElement;
    let value = target.value.replaceAll(/\s/g, '');
    if (value.length > 16) {
      value = value.substring(0, 16);
    }
    // Reinsert spaces every four digits
    const spaced = value.replace(/(\d{4})/g, '$1 ').trim();
    this.form.patchValue({ cardNumber: spaced }, { emitEvent: false });
  }

  // Formats expiry as 'MM/YY'
  formatExpiry(event: Event): void {
    const target = event.target as HTMLInputElement;
    let v = target.value.replaceAll(/\D/g, '');
    if (v.length > 4) v = v.substring(0, 4);
    if (v.length >= 3) {
      v = v.substring(0, 2) + '/' + v.substring(2);
    }
    this.form.patchValue({ expiry: v }, { emitEvent: false });
  }

  // Checks if expiry date is in the past
  private isExpiryInPast(expiry: string): boolean {
    const m = expiry.match(/^(\d{2})\/(\d{2})$/);
    if (!m) return true;
    const mm = Number(m[1]);
    const yy = Number(m[2]);
    if (mm < 1 || mm > 12) return true;
    const now = new Date();
    const currentYear = now.getFullYear() % 100; // two-digit year
    const currentMonth = now.getMonth() + 1;
    if (yy < currentYear) return true;
    if (yy === currentYear && mm < currentMonth) return true;
    return false;
  }
}
