import { Component, OnInit, signal } from '@angular/core';
import { FormBuilder, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { finalize } from 'rxjs';
import { ProductAdminItem } from '../../../models/product-admin-item.model';
import { ProductService } from '../../../services/product.service';

@Component({
  selector: 'app-product-form',
  templateUrl: './product-form.component.html',
  styleUrls: ['./product-form.component.css']
})
// Product form component
export class ProductFormComponent implements OnInit {
  readonly form = this.formBuilder.nonNullable.group({
    serialNumber: ['', [Validators.required, Validators.minLength(1), Validators.maxLength(100)]],
    name: ['', [Validators.required, Validators.minLength(1), Validators.maxLength(200)]],
    brand: ['', [Validators.required, Validators.minLength(1), Validators.maxLength(100)]],
    category: ['', [Validators.required, Validators.minLength(1), Validators.maxLength(100)]],
    description: ['', [Validators.required, Validators.minLength(1), Validators.maxLength(4000)]],
    price: [0, [Validators.required, Validators.min(0)]],
    discountPercentage: [0, [Validators.required, Validators.min(0), Validators.max(100)]],
    stockQuantity: [0, [Validators.required, Validators.min(0)]],
    imageFile: this.formBuilder.control<File | null>(null)
  });
  readonly isEdit = signal(false);
  readonly isLoading = signal(false);
  readonly isSubmitting = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly existingImagePath = signal<string | null>(null);
  readonly selectedFileName = signal<string | null>(null);

  private productId: number | null = null;

  // Initializes a new instance of product form component
  constructor(
    private readonly formBuilder: FormBuilder,
    private readonly productService: ProductService,
    private readonly route: ActivatedRoute,
    private readonly router: Router
  ) {}

  // Loads product data if in edit mode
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

    this.productId = parsedId;
    this.isEdit.set(true);
    this.form.controls.imageFile.clearValidators();
    this.form.controls.imageFile.updateValueAndValidity();

    this.loadProduct(parsedId);
  }

  // Handles file selection
  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files && input.files.length > 0 ? input.files[0] : null;
    this.form.controls.imageFile.setValue(file);
    this.form.controls.imageFile.markAsTouched();
    this.selectedFileName.set(file ? file.name : null);
  }

  // Handles form submission
  submit(): void {
    this.errorMessage.set(null);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { serialNumber, name, brand, category, description, price, discountPercentage, stockQuantity, imageFile } = this.form.getRawValue();
    if (!serialNumber || !name || !brand || !category) {
      return;
    }

    const payload = new FormData();
    payload.append('SerialNumber', serialNumber);
    payload.append('Name', name);
    payload.append('Brand', brand);
    payload.append('Category', category);
    payload.append('Description', description);
    payload.append('Price', String(Number(price ?? 0)));
    payload.append('DiscountPercentage', String(Number(discountPercentage ?? 0)));
    payload.append('StockQuantity', String(Number(stockQuantity ?? 0)));
    if (imageFile) {
      payload.append('ImageFile', imageFile);
    }

    this.isSubmitting.set(true);
    const request$ = this.isEdit() && this.productId
      ? this.productService.updateProduct(this.productId, payload)
      : this.productService.createProduct(payload);

    request$
      .pipe(finalize(() => this.isSubmitting.set(false)))
      .subscribe({
        next: () => this.router.navigateByUrl('/admin'),
        error: () => this.errorMessage.set(this.isEdit() ? 'Product update failed' : 'Product creation failed')
      });
  }

  // Sets the form to create mode
  private setCreateMode(): void {
    this.isEdit.set(false);
    this.form.controls.imageFile.setValidators([Validators.required]);
    this.form.controls.imageFile.updateValueAndValidity();
    this.existingImagePath.set(null);
    this.selectedFileName.set(null);
  }

  // Loads product details for edit mode
  private loadProduct(productId: number): void {
    this.isLoading.set(true);    this.productService
      .getAdminProductById(productId)
      .pipe(finalize(() => this.isLoading.set(false)))
      .subscribe({
        next: product => {
          if (!product) {
            this.errorMessage.set('Product not found');
            return;
          }

          this.patchForm(product);
        },
        error: () => this.errorMessage.set('Failed to load product')
      });
  }

  // Applies product values to the form
  private patchForm(product: ProductAdminItem): void {
    this.form.patchValue({
      serialNumber: product.SerialNumber,
      name: product.Name,
      brand: product.Brand,
      category: product.Category,
      description: product.Description,
      price: product.Price,
      discountPercentage: product.DiscountPercentage,
      stockQuantity: product.StockQuantity
    });
    this.existingImagePath.set(product.ImagePath);
  }
}
