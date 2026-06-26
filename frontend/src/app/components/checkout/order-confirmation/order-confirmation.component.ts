import { Component, OnInit, computed, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { finalize } from 'rxjs';
import { CartItem } from '../../../models/cart-item.model';
import { CartService } from '../../../services/cart.service';
import { SeoService } from '../../../services/seo.service';
import { CheckoutFlowService } from '../../../services/checkout-flow.service';
import { OrderService } from '../../../services/order.service';

@Component({
  selector: 'app-order-confirmation',
  templateUrl: './order-confirmation.component.html',
  styleUrls: ['./order-confirmation.component.css']
})
export class OrderConfirmationComponent implements OnInit {
  readonly orderId = signal<number | null>(null);
  readonly isSubmitting = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly draft = signal<{ shippingAddress: string; customerName: string; customerPhone: string; paymentMethod: 'Cash' | 'Card'; promoCode: string | null } | null>(null);
  readonly cartItems = computed(() => this.cartService.cartSignal());
  readonly cartSubtotal = computed(() => this.cartItems().reduce((sum, item) => sum + this.getItemTotal(item), 0));
  readonly promoAmount = computed(() => {
    const percentage = this.cartService.getPromoPercentage();
    if (!percentage) {
      return 0;
    }

    const canCumulate = this.cartService.getPromoCanCumulate();
    if (canCumulate !== false) {
      return +(this.cartSubtotal() * (percentage / 100));
    }

    const eligibleSubtotal = this.cartItems()
      .filter(item => (item.DiscountPercentage ?? 0) === 0)
      .reduce((sum, item) => sum + this.getItemTotal(item), 0);

    return +(eligibleSubtotal * (percentage / 100));
  });
  readonly shippingCost = computed(() => (this.cartSubtotal() - this.promoAmount() >= 40 ? 0 : 5));
  readonly finalTotal = computed(() => this.cartSubtotal() - this.promoAmount() + this.shippingCost());
  readonly isSuccessMode = computed(() => this.orderId() !== null);

  constructor(
    private readonly route: ActivatedRoute,
    private readonly router: Router,
    private readonly cartService: CartService,
    public readonly seoService: SeoService,
    private readonly checkoutFlowService: CheckoutFlowService,
    private readonly orderService: OrderService
  ) {}
  
  ngOnInit(): void {
    const idParam = this.route.snapshot.paramMap.get('id');
    const parsedId = idParam ? Number(idParam) : Number.NaN;

    if (Number.isNaN(parsedId)) {
      const checkoutDraft = this.checkoutFlowService.getDraft();
      if (!checkoutDraft) {
        this.router.navigateByUrl('/checkout');
        return;
      }

      this.draft.set(checkoutDraft);
      this.cartService.loadCart().subscribe();
      return;
    }

    this.orderId.set(parsedId);
    this.checkoutFlowService.clearDraft();
    setTimeout(() => {
      this.router.navigateByUrl('/');
    }, 3000);
  }

  // Confirms the order and handles success/error states
  confirmOrder(): void {
    const checkoutDraft = this.draft();
    if (!checkoutDraft) {
      this.router.navigateByUrl('/checkout');
      return;
    }

    this.errorMessage.set(null);
    this.isSubmitting.set(true);

    this.orderService
      .createOrder({
        shippingAddress: checkoutDraft.shippingAddress,
        customerName: checkoutDraft.customerName,
        customerPhone: checkoutDraft.customerPhone,
        paymentMethod: checkoutDraft.paymentMethod,
        promoCode: checkoutDraft.promoCode
      })
      .pipe(finalize(() => this.isSubmitting.set(false)))
      .subscribe({
        next: response => {
          this.checkoutFlowService.clearDraft();
          this.cartService.clearPromoCode();
          this.cartService.loadCart().subscribe();
          this.router.navigate(['/checkout/success', response.Id]);
        },
        error: error => {
          if (error?.status === 400) {
            this.errorMessage.set('Checkout failed. Please review stock availability.');
            return;
          }

          this.errorMessage.set('Checkout failed. Please try again.');
        }
      });
  }

  // Computes final price
  getFinalPrice(item: CartItem): number {
    return item.Price - (item.Price * item.DiscountPercentage / 100);
  }

  // Computes total price for a cart item
  getItemTotal(item: CartItem): number {
    return this.getFinalPrice(item) * item.Quantity;
  }
}
