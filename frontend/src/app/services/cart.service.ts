import { Injectable, effect, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, of, switchMap, tap } from 'rxjs';
import { AuthService } from './auth.service';
import { CartItem } from '../models/cart-item.model';

// Cart sync item payload
interface CartSyncItem {
  ProductId: number;
  Quantity: number;
}

// Cart sync payload
interface CartSyncPayload {
  Items: CartSyncItem[];
}

// Manages cart state for guests and authenticated users
@Injectable({ providedIn: 'root' })
export class CartService {
  readonly cartSignal = signal<CartItem[]>([]);
  readonly promoCodeSignal = signal<string | null>(null);
  readonly promoPercentageSignal = signal<number | null>(null);
  readonly promoCanCumulateSignal = signal<boolean | null>(null);
  private readonly cartUrl = '/api/cart';
  private readonly guestCartKey = 'guestCart';
  private readonly guestCartPromoKey = 'guestCartPromo';
  private hasSyncedAfterLogin = false;

  // Initializes a new instance of the service
  constructor(
    private readonly http: HttpClient,
    private readonly authService: AuthService,
  ) {
    this.initializeGuestState();

    effect(() => {
      const loggedIn = this.authService.isLoggedIn();
      if (!loggedIn) {
        this.hasSyncedAfterLogin = false;
        this.cartSignal.set(this.readGuestCart());
        return;
      }

      if (this.hasSyncedAfterLogin) {
        return;
      }

      this.hasSyncedAfterLogin = true;
      this.syncGuestCartAfterLogin();
    }, { allowSignalWrites: true });
  }

  // Loads the cart based on authentication state
  loadCart(): Observable<CartItem[]> {
    if (!this.authService.isLoggedIn()) {
      const items = this.readGuestCart();
      this.cartSignal.set(items);
      return of(items);
    }

    return this.refreshCartFromApi();
  }

  // Adds an item to the cart
  addToCart(item: CartItem): Observable<CartItem[]> {
    if (!this.authService.isLoggedIn()) {
      const updated = this.upsertGuestItem(item);
      this.cartSignal.set(updated);
      this.writeGuestCart(updated);
      return of(updated);
    }

    const payload = { ProductId: item.ProductId, Quantity: item.Quantity };
    return this.http.post<void>(this.cartUrl, payload).pipe(
      switchMap(() => this.refreshCartFromApi())
    );
  }

  // Removes an item from the cart
  removeFromCart(productId: number): Observable<CartItem[]> {
    if (!this.authService.isLoggedIn()) {
      const updated = this.cartSignal().filter(item => item.ProductId !== productId);
      this.cartSignal.set(updated);
      this.writeGuestCart(updated);
      return of(updated);
    }

    return this.http.delete<void>(`${this.cartUrl}/${productId}`).pipe(
      switchMap(() => this.refreshCartFromApi())
    );
  }

  // Clears all items from the cart
  clearCart(): Observable<CartItem[]> {
    if (!this.authService.isLoggedIn()) {
      this.cartSignal.set([]);
      this.clearGuestCart();
      return of([]);
    }

    return this.http.delete<void>(this.cartUrl).pipe(
      switchMap(() => this.refreshCartFromApi())
    );
  }

  // Updates item quantity in the cart
  updateQuantity(productId: number, quantity: number): Observable<CartItem[]> {
    if (quantity <= 0) {
      return this.removeFromCart(productId);
    }

    const updated = this.setQuantityInList(this.cartSignal(), productId, quantity);
    this.cartSignal.set(updated);

    if (!this.authService.isLoggedIn()) {
      this.writeGuestCart(updated);
      return of(updated);
    }

    return this.syncCartItems(updated, false);
  }

  // Initializes cart state for guest users
  private initializeGuestState(): void {
    if (this.authService.isLoggedIn()) {
      return;
    }

    this.cartSignal.set(this.readGuestCart());
  }

  // Syncs guest cart to server after login
  private syncGuestCartAfterLogin(): void {
    const guestItems = this.readGuestCart();
    if (guestItems.length === 0) {
      this.refreshCartFromApi().subscribe();
      return;
    }

    this.syncCartItems(guestItems, true).subscribe();
  }

  // Sets the promo code in signal and optionally in localStorage for guests
  setPromoCode(code: string | null): void {
    this.setPromoDetails(code, null, null);
  }

  // Clears the applied promo code
  clearPromoCode(): void {
    this.setPromoDetails(null, null, null);
  }

  // Sets the promo code and percentage together
  setPromoDetails(code: string | null, percentage: number | null, canCumulate: boolean | null = null): void {
    this.promoCodeSignal.set(code);
    this.promoPercentageSignal.set(percentage);
    this.promoCanCumulateSignal.set(canCumulate);

    if (!this.canUseStorage()) {
      return;
    }

    if (code === null) {
      localStorage.removeItem(this.guestCartPromoKey);
      return;
    }

    localStorage.setItem(this.guestCartPromoKey, JSON.stringify({ code, percentage, canCumulate }));
  }

  // Gets the promo code from signal or localStorage for guests
  getPromoCode(): string | null {
    this.restorePromoFromStorage();
    return this.promoCodeSignal();
  }

  // Gets the promo percentage from signal or storage
  getPromoPercentage(): number | null {
    this.restorePromoFromStorage();
    return this.promoPercentageSignal();
  }

  // Gets whether the promo can cumulate with discounted items
  getPromoCanCumulate(): boolean | null {
    this.restorePromoFromStorage();
    return this.promoCanCumulateSignal();
  }

  // Refreshes the cart from the API
  private refreshCartFromApi(): Observable<CartItem[]> {
    return this.http.get<CartItem[]>(this.cartUrl).pipe(
      tap(items => this.cartSignal.set(items))
    );
  }

  // Adds or updates a guest cart item
  private upsertGuestItem(item: CartItem): CartItem[] {
    const current = this.cartSignal().length > 0
      ? [...this.cartSignal()]
      : [...this.readGuestCart()];

    const index = current.findIndex(existing => existing.ProductId === item.ProductId);
    if (index >= 0) {
      const existing = current[index];
      current[index] = {
        ...existing,
        ...item,
        Quantity: existing.Quantity + item.Quantity
      };
      return current;
    }

    current.push(item);
    return current;
  }

  // Syncs cart items with the API
  private syncCartItems(items: CartItem[], clearGuest: boolean): Observable<CartItem[]> {
    const payload: CartSyncPayload = {
      Items: items.map(item => ({
        ProductId: item.ProductId,
        Quantity: item.Quantity
      }))
    };

    return this.http.post<void>(`${this.cartUrl}/sync`, payload).pipe(
      tap(() => {
        if (clearGuest) {
          this.clearGuestCart();
        }
      }),
      switchMap(() => this.refreshCartFromApi())
    );
  }

  // Updates quantity in a list without mutating the original
  private setQuantityInList(items: CartItem[], productId: number, quantity: number): CartItem[] {
    return items
      .map(item =>
        item.ProductId === productId
          ? { ...item, Quantity: quantity }
          : item
      )
      .filter(item => item.Quantity > 0);
  }

  // Reads guest cart from storage
  private readGuestCart(): CartItem[] {
    if (!this.canUseStorage()) {
      return [];
    }

    const stored = localStorage.getItem(this.guestCartKey);
    if (!stored) {
      return [];
    }

    try {
      const parsed = JSON.parse(stored);
      return Array.isArray(parsed) ? (parsed as CartItem[]) : [];
    } catch {
      return [];
    }
  }

  // Writes guest cart to storage
  private writeGuestCart(items: CartItem[]): void {
    if (!this.canUseStorage()) {
      return;
    }

    localStorage.setItem(this.guestCartKey, JSON.stringify(items));
  }

  // Clears guest cart from storage
  private clearGuestCart(): void {
    if (!this.canUseStorage()) {
      return;
    }

    localStorage.removeItem(this.guestCartKey);
  }

  // Checks if localStorage is available
  private canUseStorage(): boolean {
    return typeof localStorage !== 'undefined';
  }

  // Restores promo details from storage
  private restorePromoFromStorage(): void {
    if (this.promoCodeSignal() !== null || !this.canUseStorage()) {
      return;
    }

    const stored = localStorage.getItem(this.guestCartPromoKey);
    if (!stored) {
      return;
    }

    try {
      const parsed = JSON.parse(stored) as { code?: string; percentage?: number; canCumulate?: boolean };
      if (parsed?.code) {
        this.promoCodeSignal.set(parsed.code);
        this.promoPercentageSignal.set(typeof parsed.percentage === 'number' ? parsed.percentage : null);
        this.promoCanCumulateSignal.set(typeof parsed.canCumulate === 'boolean' ? parsed.canCumulate : null);
        return;
      }
    } catch {
      this.promoCodeSignal.set(stored);
      this.promoPercentageSignal.set(null);
      this.promoCanCumulateSignal.set(null);
    }
  }
}
