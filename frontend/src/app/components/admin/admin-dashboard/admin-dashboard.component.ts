import { Component, OnInit, OnDestroy, signal, computed } from '@angular/core';
import { finalize, Subject, Subscription } from 'rxjs';
import { debounceTime, distinctUntilChanged } from 'rxjs/operators';
import { ProductService } from '../../../services/product.service';
import { OrderService } from '../../../services/order.service';
import { DiscountCodeService } from '../../../services/discount-code.service';
import { DiagnosticsService } from '../../../services/diagnostics.service';
import { ProductAdminItem } from '../../../models/product-admin-item.model';
import { OrderAdmin } from '../../../models/order-admin.model';
import { DiscountCode } from '../../../models/discount-code.model';
import { OrderHistoryItem } from '../../../models/order-history-item.model';
import { SeoService } from '../../../services/seo.service';
import { TestResult } from '../../../models/test-result.model';

interface SortOption {
  label: string;
  value: string;
}

@Component({
  selector: 'app-admin-dashboard',
  templateUrl: './admin-dashboard.component.html',
  styleUrls: ['./admin-dashboard.component.css']
})
// Admin dashboard component
export class AdminDashboardComponent implements OnInit, OnDestroy {
  // Accordion signals for admin sections
  readonly isProductsOpen = signal(false);
  readonly isOrdersOpen = signal(false);
  readonly isPromoCodesOpen = signal(false);
  readonly isUnitTestsOpen = signal(false);

  toggleProducts(): void {
    this.isProductsOpen.set(!this.isProductsOpen());
  }

  toggleOrders(): void {
    const next = !this.isOrdersOpen();
    this.isOrdersOpen.set(next);
    // Lazy-load orders when opening the section
    if (next && this.orders().length === 0) {
      this.loadOrders();
    }
  }

  togglePromoCodes(): void {
    const next = !this.isPromoCodesOpen();
    this.isPromoCodesOpen.set(next);
    // Lazy-load promo codes when opening the section
    if (next && this.promoCodes().length === 0) {
      this.loadPromoCodes();
    }
  }

  toggleUnitTests(): void {
    const next = !this.isUnitTestsOpen();
    this.isUnitTestsOpen.set(next);
    // Fetch unit test reports only when the section is opened
    if (next && this.unitTestReports().length === 0) {
      this.loadUnitTestReports();
    }
  }

  readonly orders = signal<OrderAdmin[]>([]);
  readonly isOrdersLoading = signal(false);
  readonly ordersSearch = signal('');
  readonly ordersPageNumber = signal(1);
  readonly ordersPageSize = 10;
  readonly ordersTotalItems = signal(0);
  
  // Sort options for orders
  readonly selectedOrdersSort = signal('newest');
  readonly ordersSortOptions: SortOption[] = [
    { label: 'Date: Newest', value: 'date_desc' },
    { label: 'Date: Oldest', value: 'date_asc' },
    { label: 'Value: High to Low', value: 'value_desc' },
    { label: 'Value: Low to High', value: 'value_asc' }
  ];
  readonly filteredOrders = computed(() => {
    const q = this.ordersSearch().trim().toLowerCase();
    if (!q) return this.orders();

    // Search orders by ID or user email
    return this.orders().filter(o => {
      const byId = o.Id.toString().includes(q);
      const byEmail = (o.UserEmail || '').toLowerCase().includes(q);
      return byId || byEmail;
    });
  });

  readonly expandedOrders = signal<number[]>([]);
  readonly orderDetails = signal<Record<number, any>>({});

  // Promo codes signals
  readonly promoCodes = signal<DiscountCode[]>([]);
  readonly isPromoCodesLoading = signal(false);
  readonly promoCodesSearch = signal('');
  readonly promoCodesPageNumber = signal(1);
  readonly promoCodesPageSize = 10;
  readonly promoCodesTotalItems = signal(0);

  readonly unitTestReports = signal<TestResult[]>([]);
  readonly isUnitTestsLoading = signal(false);

  // sort options for promo codes
  readonly selectedPromoCodesSort = signal('newest');
  readonly promoCodesSortOptions: SortOption[] = [
    { label: 'Value: High to Low', value: 'value_desc' },
    { label: 'Value: Low to High', value: 'value_asc' },
    { label: 'Expiry Date: Oldest', value: 'expiry_asc' },
    { label: 'Expiry Date: Latest', value: 'expiry_desc' },
    { label: 'Newest', value: 'newest' }
  ];
  readonly filteredPromoCodes = computed(() => {
    const q = this.promoCodesSearch().trim().toLowerCase();
    if (!q) return this.promoCodes();
    // Search promo code by ID or code string
    return this.promoCodes().filter(p => {
      const byId = p.Id.toString().includes(q);
      const byCode = (p.Code || '').toLowerCase().includes(q);
      return byId || byCode;
    });
  });

  readonly products = signal<ProductAdminItem[]>([]);
  readonly isLoading = signal(false);
  readonly selectedSort = signal('newest');
  readonly selectedBrand = signal('');
  readonly selectedCategory = signal('');
  readonly brandOptions = signal<string[]>([]);
  readonly categoryOptions = signal<string[]>([]);
  readonly filterSourceItems = signal<ProductAdminItem[]>([]);
  readonly productsPageNumber = signal(1);
  readonly productsPageSize = 10;
  readonly productsTotalItems = signal(0);

  readonly sortOptions: SortOption[] = [
    { label: 'Alphabetical', value: 'name_asc' },
    { label: 'Price: Low to High', value: 'price_asc' },
    { label: 'Price: High to Low', value: 'price_desc' },
    { label: 'Newest', value: 'newest' },
    { label: 'Top Discount', value: 'discount_desc' }
  ];

  readonly searchTerm = signal('');

  private readonly searchSubject = new Subject<string>();
  private searchSubscription?: Subscription;

  // Initializes a new instance of admin dashboard component
  constructor(
    private readonly productService: ProductService,
    private readonly orderService: OrderService,
    private readonly discountCodeService: DiscountCodeService,
    private readonly diagnosticsService: DiagnosticsService,
    readonly seoService: SeoService
  ) {}

  // Loads products on init
  ngOnInit(): void {
    this.searchSubscription = this.searchSubject
      .pipe(debounceTime(300), distinctUntilChanged())
      .subscribe(term => {
        this.searchTerm.set(term);
        this.productsPageNumber.set(1);
        this.loadProducts();
      });

    this.loadFilterSourceItems();
    this.loadProducts();
  }

  // Loads admin orders
  loadOrders(): void {
    this.isOrdersLoading.set(true);
    
    // Parse sort option (format: "field_direction")
    const sortParts = this.selectedOrdersSort().split('_');
    const sortBy = sortParts[0];
    const sortOrder = sortParts[1];

    this.orderService
      .getAllOrdersAdminWithCount(
        this.ordersPageNumber(),
        this.ordersPageSize,
        sortBy,
        sortOrder
      )
      .pipe(finalize(() => this.isOrdersLoading.set(false)))
      .subscribe({
        next: result => {
          this.orders.set(result.data);
          this.ordersTotalItems.set(result.totalCount);
        },
        error: () => {
          this.orders.set([]);
          this.ordersTotalItems.set(0);
        }
      });
  }

  // Toggle expand/collapse for a single order row; lazy-loads order details
  toggleOrderExpand(orderId: number): void {
    const expanded = this.expandedOrders();
    const idx = expanded.indexOf(orderId);
    if (idx >= 0) {
      // collapse
      const copy = [...expanded];
      copy.splice(idx, 1);
      this.expandedOrders.set(copy);
      return;
    }

    // expand
    this.expandedOrders.set([...expanded, orderId]);

    // fetch details if not cached
    if (!this.orderDetails()[orderId]) {
      this.orderService.getOrderById(orderId).subscribe({
        next: detail => {
          const map = { ...this.orderDetails() };
          map[orderId] = detail;
          this.orderDetails.set(map);
        },
        error: () => {
          const map = { ...this.orderDetails() };
          map[orderId] = null;
          this.orderDetails.set(map);
        }
      });
    }
  }

  isOrderExpanded(orderId: number): boolean {
    return this.expandedOrders().includes(orderId);
  }

  // Handles sorting change
  onSortChange(event: Event): void {
    const value = (event.target as HTMLSelectElement).value;
    this.selectedSort.set(value);
    this.productsPageNumber.set(1);
    this.loadProducts();
  }

  // Handles brand filter change
  onBrandChange(event: Event): void {
    const value = (event.target as HTMLSelectElement).value;
    this.selectedBrand.set(value);
    this.productsPageNumber.set(1);
    this.updateFilterOptionsFromSource(this.filterSourceItems());
    this.loadProducts();
  }

  // Handles category filter change
  onCategoryChange(event: Event): void {
    const value = (event.target as HTMLSelectElement).value;
    this.selectedCategory.set(value);
    this.productsPageNumber.set(1);
    this.updateFilterOptionsFromSource(this.filterSourceItems());
    this.loadProducts();
  }

  // Handles orders sort change
  onOrdersSortChange(event: Event): void {
    const value = (event.target as HTMLSelectElement).value;
    this.selectedOrdersSort.set(value);
    this.ordersPageNumber.set(1);
    this.loadOrders();
  }

  // Handles promo codes sort change
  onPromoCodesSortChange(event: Event): void {
    const value = (event.target as HTMLSelectElement).value;
    this.selectedPromoCodesSort.set(value);
    this.promoCodesPageNumber.set(1);
    this.loadPromoCodes();
  }

  // Refreshes the product list
  loadProducts(): void {
    this.isLoading.set(true);

    this.productService
      .getAdminProductsWithCount(
        this.productsPageNumber(),
        this.productsPageSize,
        this.selectedSort(),
        this.selectedBrand() || undefined,
        this.selectedCategory() || undefined,
        this.searchTerm()
      )
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: result => {
          this.products.set(result.data);
          this.productsTotalItems.set(result.totalCount);
          const sourceItems = this.filterSourceItems();
          this.updateFilterOptionsFromSource(sourceItems.length ? sourceItems : result.data);
        },
        error: () => {
          this.products.set([]);
          this.productsTotalItems.set(0);
        }
      });
  }

  // Handles product page changes without collapsing the products section
  onProductsPageChanged(pageNumber: number): void {
    this.productsPageNumber.set(pageNumber);
    this.loadProducts();
  }

  // Handles order page changes without collapsing the orders section
  onOrdersPageChanged(pageNumber: number): void {
    this.ordersPageNumber.set(pageNumber);
    this.loadOrders();
  }

  // Updates brand and category filter options based on loaded products
  private loadFilterSourceItems(): void {
    this.productService
      .getAdminProductsWithCount(1, 1000, 'name_asc')
      .subscribe({
        next: result => {
          this.filterSourceItems.set(result.data);
          this.updateFilterOptionsFromSource(result.data);
        },
        error: () => {
          this.filterSourceItems.set([]);
        }
      });
  }

  private updateFilterOptionsFromSource(items: ProductAdminItem[]): void {
    const selectedBrand = this.selectedBrand();
    const selectedCategory = this.selectedCategory();

    const categorySource = selectedBrand
      ? items.filter(product => product.Brand === selectedBrand)
      : items;

    const brandSource = selectedCategory
      ? items.filter(product => product.Category === selectedCategory)
      : items;

    const categorySet = new Set<string>();
    const brandSet = new Set<string>();

    for (const product of categorySource) {
      if (product.Category) {
        categorySet.add(product.Category);
      }
    }

    for (const product of brandSource) {
      if (product.Brand) {
        brandSet.add(product.Brand);
      }
    }

    const categories = Array.from(categorySet).sort((a, b) => a.localeCompare(b));
    const brands = Array.from(brandSet).sort((a, b) => a.localeCompare(b));

    this.categoryOptions.set(categories);
    this.brandOptions.set(brands);

    let didReset = false;
    if (selectedBrand && !brands.includes(selectedBrand)) {
      this.selectedBrand.set('');
      didReset = true;
    }

    if (selectedCategory && !categories.includes(selectedCategory)) {
      this.selectedCategory.set('');
      didReset = true;
    }

    if (didReset) {
      this.updateFilterOptionsFromSource(items);
    }
  }

  // Toggles product status and reloads table data
  toggleProductStatus(product: ProductAdminItem): void {
    this.productService.toggleProductStatus(product.Id).subscribe({
      next: () => this.loadProducts(),
      error: () => this.loadProducts()
    });
  }

  // Called on search input change, emits into the debounced subject
  onSearchInput(event: Event): void {
    const value = (event.target as HTMLInputElement).value ?? '';
    this.searchSubject.next(value.trim());
  }

  // Loads admin promo codes
  loadPromoCodes(): void {
    this.isPromoCodesLoading.set(true);
    
    // Parse sort option
    const sortValue = this.selectedPromoCodesSort();
    let sortBy: string | undefined;
    let sortOrder: string | undefined;

    if (sortValue !== 'newest') {
      const sortParts = sortValue.split('_');
      sortBy = sortParts[0];
      sortOrder = sortParts[1];
    }

    this.discountCodeService
      .getAdminCodesWithCount(
        this.promoCodesPageNumber(),
        this.promoCodesPageSize,
        sortBy,
        sortOrder
      )
      .pipe(finalize(() => this.isPromoCodesLoading.set(false)))
      .subscribe({
        next: result => {
          this.promoCodes.set(result.data);
          this.promoCodesTotalItems.set(result.totalCount);
        },
        error: () => {
          this.promoCodes.set([]);
          this.promoCodesTotalItems.set(0);
        }
      });
  }

  loadUnitTestReports(): void {
    this.isUnitTestsLoading.set(true);
    this.diagnosticsService
      .getUnitTestReports()
      .pipe(finalize(() => this.isUnitTestsLoading.set(false)))
      .subscribe({
        next: reports => this.unitTestReports.set(reports ?? []),
        error: () => this.unitTestReports.set([])
      });
  }

  // Handles promo codes page changes without collapsing the section
  onPromoCodesPageChanged(pageNumber: number): void {
    this.promoCodesPageNumber.set(pageNumber);
    this.loadPromoCodes();
  }

  // Toggles promo code status (disable/enable) and reloads table
  togglePromoCodeStatus(promoCode: DiscountCode): void {
    this.discountCodeService.toggleCode(promoCode.Id).subscribe({
      next: () => this.loadPromoCodes(),
      error: () => this.loadPromoCodes()
    });
  }

  // Calculates the subtotal of order items before the promo discount
  getOrderItemsSubtotal(orderId: number): number {
    const order = this.orderDetails()[orderId];
    const items = (order?.Items ?? []) as OrderHistoryItem[];
    return items.reduce((sum, item) => sum + (item.UnitPriceAtPurchase * item.Quantity), 0);
  }

  // Calculates the discount amount for an expanded order
  getOrderDiscountAmount(orderId: number): number {
    const order = this.orderDetails()[orderId];
    if (!order?.PromoCodeApplied) {
      return 0;
    }

    const subtotalAfterPromo = Number(order.TotalAmount ?? 0) - Number(order.ShippingCost ?? 0);
    const discount = this.getOrderItemsSubtotal(orderId) - subtotalAfterPromo;
    return Math.max(discount, 0);
  }

  // Unsubscribes from search observable on destroy
  ngOnDestroy(): void {
    this.searchSubscription?.unsubscribe();
  }
}
