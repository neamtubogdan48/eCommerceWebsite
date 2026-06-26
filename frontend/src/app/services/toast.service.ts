import { Injectable, signal } from '@angular/core';

// Handles toast messages
@Injectable({ providedIn: 'root' })
export class ToastService {
  readonly message = signal<string | null>(null);
  readonly isVisible = signal(false);
  private hideTimeoutId: ReturnType<typeof setTimeout> | null = null;

  // Shows a toast message for a fixed duration
  show(message: string, durationMs = 3000): void {
    if (this.hideTimeoutId) {
      // Reset the previous timeout so repeated toasts do not fight each other.
      clearTimeout(this.hideTimeoutId);
      this.hideTimeoutId = null;
    }

    this.message.set(message);
    this.isVisible.set(true);

    this.hideTimeoutId = setTimeout(() => {
      this.isVisible.set(false);
      this.message.set(null);
      this.hideTimeoutId = null;
    }, durationMs);
  }
}
