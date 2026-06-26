import { Component, computed, OnInit, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { CartItem } from '../../models/cart-item.model';
import { AuthService } from '../../services/auth.service';
import { CartService } from '../../services/cart.service';
import { SeoService } from '../../services/seo.service';

@Component({
  selector: 'app-cart',
  templateUrl: './cart.component.html',
  styleUrls: ['./cart.component.css']
})
// Cart component
export class CartComponent implements OnInit {
  readonly isLoading = signal(false);
  readonly promoMessage = signal<string | null>(null);
  readonly cartItems = computed(() => this.cartService.cartSignal());
  readonly cartTotal = computed(() =>
    this.cartItems().reduce((sum, item) => sum + this.getItemTotal(item), 0)
  );
  readonly isCartEmpty = computed(() => this.cartItems().length === 0);

  readonly promoCode = signal('');
  readonly appliedPromo = signal<{ code: string; percentage: number } | null>(null);

  // Config 
  private readonly STANDARD_SHIPPING_COST = 5;
  private readonly FREE_SHIPPING_THRESHOLD = 40;

  readonly promoAmount = computed(() => {
    const percentage = this.cartService.getPromoPercentage();
    if (!percentage) {
      return 0;
    }

    // Non-cumulative codes only apply to items that are not discounted
    const canCumulate = this.cartService.getPromoCanCumulate();
    if (canCumulate !== false) {
      return +(this.cartTotal() * (percentage / 100));
    }

    const eligibleSubtotal = this.cartItems()
      .filter(item => (item.DiscountPercentage ?? 0) === 0)
      .reduce((sum, item) => sum + this.getItemTotal(item), 0);

    return +(eligibleSubtotal * (percentage / 100));
  });

  readonly subtotalAfterPromo = computed(() => this.cartTotal() - this.promoAmount());

  readonly shippingCost = computed(() => (this.subtotalAfterPromo() >= this.FREE_SHIPPING_THRESHOLD ? 0 : this.STANDARD_SHIPPING_COST));

  readonly finalTotal = computed(() => +(this.subtotalAfterPromo() + this.shippingCost()));

  // Initializes a new instance of cart component
  constructor(
    private readonly cartService: CartService,
    private readonly authService: AuthService,
    private readonly router: Router,
    readonly seoService: SeoService
    , private readonly http: HttpClient
  ) {}

  // Loads cart items on init
  ngOnInit(): void {
    this.isLoading.set(true);
    this.cartService.loadCart().subscribe({
      next: () => this.isLoading.set(false),
      error: () => this.isLoading.set(false)
    });

    // load promo if present
    const existing = this.cartService.getPromoCode();
    if (existing) {
      this.promoCode.set(existing);
      // Try to validate on load
      this.applyPromo();
    }
  }

  // Increases item quantity without exceeding stock
  increase(item: CartItem): void {
    if (item.Quantity >= item.StockQuantity) {
      return;
    }

    this.cartService.updateQuantity(item.ProductId, item.Quantity + 1).subscribe();
  }

  // Decreases item quantity without dropping below one
  decrease(item: CartItem): void {
    if (item.Quantity <= 1) {
      return;
    }

    this.cartService.updateQuantity(item.ProductId, item.Quantity - 1).subscribe();
  }

  // Removes item from cart
  remove(item: CartItem): void {
    this.cartService.removeFromCart(item.ProductId).subscribe();
  }

  // Removes all items from cart
  removeAll(): void {
    this.cartService.clearCart().subscribe();
  }

  // Sends the user to login if checkout requires authentication
  checkout(): void {
    if (!this.authService.isLoggedIn()) {
      this.router.navigateByUrl('/login');
      return;
    }

    this.router.navigateByUrl('/checkout');
  }

  // Apply promo code and calculate discount
  applyPromo(): void {
    this.promoMessage.set(null);

    const code = (this.promoCode() ?? '').toString().trim();
    if (!code) {
      this.appliedPromo.set(null);
      this.cartService.setPromoDetails(null, null, null);
      this.promoMessage.set(null);
      return;
    }

    // backend call to validate code and get percentage
    this.http.get<any>(`/api/discountcodes/validate/${encodeURIComponent(code)}`).subscribe({
      next: dto => {
        // Support both camelCase and PascalCase responses from the API layer
        const percentage = dto?.discountPercentage ?? dto?.DiscountPercentage ?? dto?.Percentage;
        const canCumulate = dto?.canCumulate ?? dto?.CanCumulate ?? false;

        if (percentage == null) {
          this.appliedPromo.set(null);
          this.cartService.setPromoDetails(null, null, null);
          this.promoMessage.set('Invalid promo code');
          return;
        }

        const eligibleSubtotal = this.cartItems()
          .filter(item => (item.DiscountPercentage ?? 0) === 0)
          .reduce((sum, item) => sum + this.getItemTotal(item), 0);

        if (!canCumulate && eligibleSubtotal <= 0) {
          this.appliedPromo.set(null);
          this.cartService.setPromoDetails(null, null, null);
          this.promoMessage.set('This voucher cannot be used with the items in your cart');
          return;
        }

        // store applied promo in signal and cart service for persistence
        const normalizedCode = dto?.code ?? dto?.Code ?? code;
        const normalizedPercentage = Number(percentage);
        this.appliedPromo.set({ code: normalizedCode, percentage: normalizedPercentage });
        this.cartService.setPromoDetails(normalizedCode, normalizedPercentage, canCumulate);
        this.promoMessage.set(null);
      },
      error: error => {
        this.appliedPromo.set(null);
        this.cartService.setPromoDetails(null, null, null);
        const message = error?.error?.error ?? error?.error?.message ?? '';
        if (typeof message === 'string') {
          if (message.toLowerCase().includes('expired')) {
            this.promoMessage.set('Expired promo code');
            return;
          }

          if (message.toLowerCase().includes('invalid')) {
            this.promoMessage.set('Invalid promo code');
            return;
          }
        }

        this.promoMessage.set('Invalid promo code');
      }
    });
  }

  // Computes the final price for a cart item
  getFinalPrice(item: CartItem): number {
    return item.Price - (item.Price * item.DiscountPercentage / 100);
  }

  // Computes total price for a cart line
  getItemTotal(item: CartItem): number {
    return this.getFinalPrice(item) * item.Quantity;
  }
}
