import { Component, OnInit, signal } from '@angular/core';
import { FormBuilder, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { finalize } from 'rxjs';
import { DiscountCode } from '../../../models/discount-code.model';
import { DiscountCodeService, DiscountCodeUpsertRequest } from '../../../services/discount-code.service';

@Component({
  selector: 'app-promo-code-form',
  templateUrl: './promo-code-form.component.html',
  styleUrls: ['./promo-code-form.component.css']
})
export class PromoCodeFormComponent implements OnInit {
  readonly form = this.formBuilder.nonNullable.group({
    code: ['', [Validators.required, Validators.minLength(1), Validators.maxLength(50)]],
    discountPercentage: [0, [Validators.required, Validators.min(1), Validators.max(100)]],
    expiryDate: ['', [Validators.required]],
    canCumulate: [false]
  });

  readonly isEdit = signal(false);
  readonly isLoading = signal(false);
  readonly isSubmitting = signal(false);
  readonly errorMessage = signal<string | null>(null);

  private promoCodeId: number | null = null;
  private currentIsActive = true;

  constructor(
    private readonly formBuilder: FormBuilder,
    private readonly discountCodeService: DiscountCodeService,
    private readonly route: ActivatedRoute,
    private readonly router: Router
  ) {}

  // Initializes component and loads promo code if in edit mode
  ngOnInit(): void {
    const idParam = this.route.snapshot.paramMap.get('id');
    if (!idParam) {
      this.setCreateMode();
      return;
    }

    const parsedId = Number(idParam);
    if (Number.isNaN(parsedId)) {
      this.setCreateMode();
      return;
    }

    this.promoCodeId = parsedId;
    this.isEdit.set(true);
    this.loadPromoCode(parsedId);
  }

  // Submits the form
  submit(): void {
    this.errorMessage.set(null);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { code, discountPercentage, expiryDate, canCumulate } = this.form.getRawValue();
    const normalizedExpiryDate = this.parseDisplayDate(expiryDate);
    if (!normalizedExpiryDate) {
      this.errorMessage.set('Expiry date must use dd/mm/yyyy');
      return;
    }

    // Send the backend the normalized ISO date string
    const payload: DiscountCodeUpsertRequest = {
      Code: code,
      DiscountPercentage: discountPercentage,
      ExpiryDate: normalizedExpiryDate,
      CanCumulate: canCumulate,
      IsActive: this.isEdit() ? this.currentIsActive : true
    };

    this.isSubmitting.set(true);
    const request$ = this.isEdit() && this.promoCodeId
      ? this.discountCodeService.updatePromoCode(this.promoCodeId, payload)
      : this.discountCodeService.createPromoCode(payload);

    request$
      .pipe(finalize(() => this.isSubmitting.set(false)))
      .subscribe({
        next: () => this.router.navigateByUrl('/admin'),
        error: () => this.errorMessage.set(this.isEdit() ? 'Promo code update failed' : 'Promo code creation failed')
      });
  }

  // Formats the expiry date as dd/mm/yyyy while typing
  onExpiryDateInput(event: Event): void {
    const input = event.target as HTMLInputElement;
    const digits = (input.value ?? '').replaceAll(/\D/g, '').slice(0, 8);

    let formatted = digits;
    if (digits.length > 4) {
      formatted = `${digits.slice(0, 2)}/${digits.slice(2, 4)}/${digits.slice(4)}`;
    } else if (digits.length > 2) {
      formatted = `${digits.slice(0, 2)}/${digits.slice(2)}`;
    }

    this.form.controls.expiryDate.setValue(formatted, { emitEvent: false });
    input.value = formatted;
  }

  // Resets form to create mode
  private setCreateMode(): void {
    this.isEdit.set(false);
    this.errorMessage.set(null);
  }

  // Loads promo code details for editing
  private loadPromoCode(promoCodeId: number): void {
    this.isLoading.set(true);
    this.discountCodeService
      .getAdminCodeById(promoCodeId)
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: promoCode => {
          if (!promoCode) {
            this.errorMessage.set('Promo code not found');
            return;
          }
          this.patchForm(promoCode);
        },
        error: () => this.errorMessage.set('Failed to load promo code')
      });
  }

  // Patches form values with promo code details
  private patchForm(promoCode: DiscountCode): void {
    this.currentIsActive = promoCode.IsActive;
    this.form.patchValue({
      code: promoCode.Code,
      discountPercentage: promoCode.DiscountPercentage,
      expiryDate: this.formatDisplayDate(promoCode.ExpiryDate),
      canCumulate: promoCode.CanCumulate
    });
  }

  // Formats backend ISO date to dd/mm/yyyy for display
  private formatDisplayDate(value: string): string {
    if (!value) {
      return '';
    }

    const date = new Date(value);
    if (Number.isNaN(date.getTime())) {
      return '';
    }

    const day = String(date.getDate()).padStart(2, '0');
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const year = date.getFullYear();
    return `${day}/${month}/${year}`;
  }

  // Parses dd/mm/yyyy into ISO date string for the API
  private parseDisplayDate(value: string): string | null {
    const match = /^(\d{2})\/(\d{2})\/(\d{4})$/.exec((value ?? '').trim());
    if (!match) {
      return null;
    }

    // Validate the composed date before converting it to the API format.
    const day = Number(match[1]);
    const month = Number(match[2]);
    const year = Number(match[3]);
    const date = new Date(year, month - 1, day);

    if (
      date.getFullYear() !== year ||
      date.getMonth() !== month - 1 ||
      date.getDate() !== day
    ) {
      return null;
    }

    return `${year.toString().padStart(4, '0')}-${match[2]}-${match[1]}`;
  }
}
