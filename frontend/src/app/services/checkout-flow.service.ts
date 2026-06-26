import { Injectable, signal } from '@angular/core';

export interface CheckoutDraft {
  shippingAddress: string;
  customerName: string;
  customerPhone: string;
  paymentMethod: 'Cash' | 'Card';
  promoCode: string | null;
}

@Injectable({ providedIn: 'root' })
export class CheckoutFlowService {
  private readonly draftSignal = signal<CheckoutDraft | null>(null);
  private readonly storageKey = 'checkoutDraft';

  constructor() {
    this.restoreDraft();
  }

  setDraft(draft: CheckoutDraft): void {
    this.draftSignal.set(draft);
    this.writeDraft(draft);
  }

  getDraft(): CheckoutDraft | null {
    return this.draftSignal();
  }

  clearDraft(): void {
    this.draftSignal.set(null);
    if (this.canUseStorage()) {
      localStorage.removeItem(this.storageKey);
    }
  }

  private restoreDraft(): void {
    if (!this.canUseStorage()) {
      return;
    }

    // Restore only fully populated drafts
    const stored = localStorage.getItem(this.storageKey);
    if (!stored) {
      return;
    }

    try {
      const parsed = JSON.parse(stored) as CheckoutDraft;
      if (parsed?.shippingAddress && parsed?.customerName && parsed?.customerPhone && parsed?.paymentMethod) {
        this.draftSignal.set(parsed);
      }
    } catch {
      localStorage.removeItem(this.storageKey);
    }
  }

  private writeDraft(draft: CheckoutDraft): void {
    if (!this.canUseStorage()) {
      return;
    }

    // Save the checkout draft to storage to prevent data loss on page change
    localStorage.setItem(this.storageKey, JSON.stringify(draft));
  }

  private canUseStorage(): boolean {
    return typeof localStorage !== 'undefined';
  }
}
