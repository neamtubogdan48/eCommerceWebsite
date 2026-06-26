import { Component, OnDestroy, OnInit, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { finalize } from 'rxjs';
import { CartService } from '../../../services/cart.service';
import { ProductService } from '../../../services/product.service';
import { SeoService } from '../../../services/seo.service';
import { AuthService } from '../../../services/auth.service';
import { NotificationsService } from '../../../services/notifications.service';
import { ToastService } from '../../../services/toast.service';
import { ProductDetail } from '../../../models/product-detail.model';

@Component({
  selector: 'app-product-detail',
  templateUrl: './product-detail.component.html',
  styleUrls: ['./product-detail.component.css']
})
// Product detail component
export class ProductDetailComponent implements OnInit, OnDestroy {
  readonly product = signal<ProductDetail | null>(null);
  readonly isLoading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly isSubscribingToAlerts = signal(false);
  readonly isUnsubscribingFromAlerts = signal(false);
  readonly isCheckingAlertSubscription = signal(false);
  readonly isAlertSubscribed = signal(false);
  readonly subscribeSuccessMessage = signal<string | null>(null);
  readonly subscribeSuccessIsDeactivated = signal(false);
  readonly subscribeErrorMessage = signal<string | null>(null);
  readonly isLoggedIn = this.authService.isLoggedIn;

  // Initializes a new instance of product detail component
  constructor(
    private readonly productService: ProductService,
    private readonly cartService: CartService,
    private readonly route: ActivatedRoute,
    private readonly seoService: SeoService,
    private readonly authService: AuthService,
    private readonly notificationsService: NotificationsService,
    private readonly toastService: ToastService
  ) {}

  // Loads product data on init
  ngOnInit(): void {
    const slugParam = this.route.snapshot.paramMap.get('slug');
    const parsedId = this.extractProductId(slugParam);

    if (parsedId === null) {
      // Invalid slugs are treated as missing products
      this.errorMessage.set('Product not found');
      this.seoService.setProductNotFoundSeo();
      return;
    }

    this.loadProduct(parsedId);
  }

  // Removes injected SEO script when the component is destroyed
  ngOnDestroy(): void {
    this.seoService.clearProductJsonLd();
  }

  // Adds the product to the cart
  addToCart(item: ProductDetail): void {
    if (item.StockQuantity <= 0) {
      // Out-of-stock items do not trigger a cart request
      return;
    }

    this.cartService
      .addToCart({
        ProductId: item.Id,
        Name: item.Name,
        Brand: item.Brand,
        Category: item.Category,
        Price: item.Price,
        DiscountPercentage: item.DiscountPercentage,
        StockQuantity: item.StockQuantity,
        Quantity: 1,
        ImagePath: item.ImagePath
      })
      .subscribe({
        next: () => this.toastService.show('Product added to cart!')
      });
  }

  // Computes discounted price
  getDiscountedPrice(item: ProductDetail): number {
    return item.Price - (item.Price * item.DiscountPercentage / 100);
  }

  // Subscribes the logged-in user to product alerts
  toggleAlertSubscription(productId: number): void {
    if (!this.isLoggedIn()) {
      return;
    }

    // Toggle subscription state
    if (this.isAlertSubscribed()) {
      this.unsubscribeFromAlerts(productId);
      return;
    }

    this.subscribeToAlerts(productId);
  }

  // Subscribes the logged-in user to product alerts
  private subscribeToAlerts(productId: number): void {
    this.isSubscribingToAlerts.set(true);
    this.subscribeSuccessMessage.set(null);
    this.subscribeErrorMessage.set(null);

    this.notificationsService
      .subscribe(productId)
      .pipe(finalize(() => this.isSubscribingToAlerts.set(false)))
      .subscribe({
        next: () => {
          this.subscribeSuccessIsDeactivated.set(false);
          this.isAlertSubscribed.set(true);
          this.subscribeSuccessMessage.set('Alerts activated.');
        },
        error: () => this.subscribeErrorMessage.set('Failed to set alert. Please try again.')
      });
  }

  // Unsubscribes the logged-in user from product alerts
  private unsubscribeFromAlerts(productId: number): void {
    this.isUnsubscribingFromAlerts.set(true);
    this.subscribeSuccessMessage.set(null);
    this.subscribeErrorMessage.set(null);

    this.notificationsService
      .unsubscribe(productId)
      .pipe(finalize(() => this.isUnsubscribingFromAlerts.set(false)))
      .subscribe({
        next: () => {
          this.subscribeSuccessIsDeactivated.set(true);
          this.isAlertSubscribed.set(false);
          this.subscribeSuccessMessage.set('Alerts deactivated.');
        },
        error: () => this.subscribeErrorMessage.set('Failed to remove alert. Please try again.')
      });
  }

  // Loads the logged-in user's notification state for the current product
  private loadAlertSubscriptionState(productId: number): void {
    if (!this.isLoggedIn()) {
      this.isAlertSubscribed.set(false);
      return;
    }

    // Check the current subscription state for the product and sets the initial toggle state
    this.isCheckingAlertSubscription.set(true);
    this.notificationsService
      .isSubscribed(productId)
      .pipe(finalize(() => this.isCheckingAlertSubscription.set(false)))
      .subscribe({
        next: response => this.isAlertSubscribed.set(response.isSubscribed),
        error: () => this.isAlertSubscribed.set(false)
      });
  }

  // Loads product from the API
  private loadProduct(productId: number): void {
    this.isLoading.set(true);
    this.errorMessage.set(null);

    this.productService
      .getProductById(productId)
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: item => {
          this.product.set(item);
          this.seoService.setProductDetailSeo(item);
          this.loadAlertSubscriptionState(item.Id);
        },
        error: () => {
          this.errorMessage.set('Product not found');
          this.seoService.setProductNotFoundSeo();
        }
      });
  }

  // Extracts the product id from a slug in the format "id-name"
  private extractProductId(slug: string | null): number | null {
    if (!slug) {
      return null;
    }

    const idPart = slug.split('-')[0];
    const parsedId = Number(idPart);

    return Number.isInteger(parsedId) && parsedId > 0 ? parsedId : null;
  }
}
