import { Component, OnInit, OnDestroy, signal } from '@angular/core';
import { finalize, Subject, Subscription } from 'rxjs';
import { debounceTime, distinctUntilChanged } from 'rxjs/operators';
import { CartService } from '../../../services/cart.service';
import { ProductService } from '../../../services/product.service';
import { SeoService } from '../../../services/seo.service';
import { ToastService } from '../../../services/toast.service';
import { ProductListItem } from '../../../models/product-list-item.model';

interface SortOption {
  label: string;
  value: string;
}

@Component({
  selector: 'app-product-list',
  templateUrl: './product-list.component.html',
  styleUrls: ['./product-list.component.css']
})
// Product list component
export class ProductListComponent implements OnInit, OnDestroy {
  readonly products = signal<ProductListItem[]>([]);
  readonly isLoading = signal(false);
  readonly selectedSort = signal('newest');
  readonly selectedBrand = signal('');
  readonly selectedCategory = signal('');
  readonly brandOptions = signal<string[]>([]);
  readonly categoryOptions = signal<string[]>([]);
  readonly filterSourceItems = signal<ProductListItem[]>([]);
  readonly searchTerm = signal('');
  readonly totalItems = signal(0);
  readonly sortOptions: SortOption[] = [
    { label: 'Alphabetical', value: 'name_asc' },
    { label: 'Price: Low to High', value: 'price_asc' },
    { label: 'Price: High to Low', value: 'price_desc' },
    { label: 'Newest', value: 'newest' },
    { label: 'Top Discount', value: 'discount_desc' }
  ];

  readonly pageNumber = signal(1);
  readonly pageSize = 12;
  private readonly searchSubject = new Subject<string>();
  private searchSubscription?: Subscription;

  // Initializes a new instance of product list component
  constructor(
    private readonly productService: ProductService,
    private readonly cartService: CartService,
    readonly seoService: SeoService,
    private readonly toastService: ToastService
  ) {}

  // Loads products on init
  ngOnInit(): void {
    // Wire debounced search
    this.searchSubscription = this.searchSubject
      .pipe(debounceTime(300), distinctUntilChanged())
      .subscribe(term => {
        this.searchTerm.set(term);
        this.seoService.setProductListSeo(this.selectedCategory());
        this.loadProducts();
      });

    this.seoService.setProductListSeo(this.selectedCategory());
    this.loadFilterSourceItems();
    this.loadProducts();
  }

  // Handles sorting change
  onSortChange(event: Event): void {
    const value = (event.target as HTMLSelectElement).value;
    this.selectedSort.set(value);
    this.pageNumber.set(1);
    this.seoService.setProductListSeo(this.selectedCategory());
    this.loadProducts();
  }

  // Handles brand filter change
  onBrandChange(event: Event): void {
    const value = (event.target as HTMLSelectElement).value;
    this.selectedBrand.set(value);
    this.pageNumber.set(1);
    this.updateFilterOptionsFromSource(this.filterSourceItems());
    this.seoService.setProductListSeo(this.selectedCategory());
    this.loadProducts();
  }

  // Handles category filter change
  onCategoryChange(event: Event): void {
    const value = (event.target as HTMLSelectElement).value;
    this.selectedCategory.set(value);
    this.pageNumber.set(1);
    this.updateFilterOptionsFromSource(this.filterSourceItems());
    this.seoService.setProductListSeo(this.selectedCategory());
    this.loadProducts();
  }

  // Adds a product to the cart
  addToCart(product: ProductListItem): void {
    if (product.StockQuantity <= 0) {
      // Ignore out-of-stock items
      return;
    }

    this.cartService
      .addToCart({
        ProductId: product.Id,
        Name: product.Name,
        Brand: product.Brand,
        Category: product.Category,
        Price: product.Price,
        DiscountPercentage: product.DiscountPercentage,
        StockQuantity: product.StockQuantity,
        Quantity: 1,
        ImagePath: product.ImagePath
      })
      .subscribe({
        next: () => this.toastService.show('Product added to cart!')
      });
  }

  // Computes discounted price
  getDiscountedPrice(product: ProductListItem): number {
    return product.Price - (product.Price * product.DiscountPercentage / 100);
  }

  // Loads products from the API
  private loadProducts(): void {
    this.isLoading.set(true);

    this.productService
      .getProductsWithCount(
        this.pageNumber(),
        this.pageSize,
        this.selectedSort(),
        this.selectedBrand(),
        this.selectedCategory(),
        this.searchTerm()
      )
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: result => {
          this.products.set(result.data);
          this.totalItems.set(result.totalCount);
          const sourceItems = this.filterSourceItems();
          this.updateFilterOptionsFromSource(sourceItems.length ? sourceItems : result.data);
        },
        error: () => {
          this.products.set([]);
          this.totalItems.set(0);
        }
      });
  }

  // Handles page changes from pagination component
  onPageChanged(pageNumber: number): void {
    this.pageNumber.set(pageNumber);
    this.loadProducts();
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  // Called on input change, emits into the debounced subject
  onSearchInput(event: Event): void {
    const value = (event.target as HTMLInputElement).value ?? '';
    this.searchSubject.next(value.trim());
  }

  // Unsubscribes from search observable on destroy
  ngOnDestroy(): void {
    this.searchSubscription?.unsubscribe();
  }

  // Updates brand and category options based on current data
  private loadFilterSourceItems(): void {
    this.productService
      .getProductsWithCount(1, 1000, 'name_asc')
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

  // Updates the filter dropdown options based on the current product list
  private updateFilterOptionsFromSource(items: ProductListItem[]): void {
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
}
