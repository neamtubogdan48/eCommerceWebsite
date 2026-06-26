import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ProductAdminItem } from '../models/product-admin-item.model';
import { ProductDetail } from '../models/product-detail.model';
import { ProductListItem } from '../models/product-list-item.model';

export interface PagedResponse<T> {
  data: T[];
  totalCount: number;
}

// Handles product API calls
@Injectable({ providedIn: 'root' })
export class ProductService {
  private readonly productUrl = '/api/products';

  // Initializes a new instance of product service
  constructor(private readonly http: HttpClient) {}

  // Gets products with paging, sorting, and optional filters
  getProducts(
    pageNumber: number,
    pageSize: number,
    sortBy: string,
    brand?: string,
    category?: string,
    searchTerm?: string
  ): Observable<ProductListItem[]> {
    let params = new HttpParams()
      .set('pageNumber', pageNumber)
      .set('pageSize', pageSize);

    if (sortBy) {
      params = params.set('sortBy', sortBy);
    }

    if (brand) {
      params = params.set('brand', brand);
    }

    if (category) {
      params = params.set('category', category);
    }

    if (searchTerm) {
      params = params.set('searchTerm', searchTerm);
    }

    return this.http.get<ProductListItem[]>(this.productUrl, { params });
  }

  // Gets products with paging and total count
  getProductsWithCount(
    pageNumber: number,
    pageSize: number,
    sortBy: string,
    brand?: string,
    category?: string,
    searchTerm?: string
  ): Observable<PagedResponse<ProductListItem>> {
    let params = new HttpParams()
      .set('pageNumber', pageNumber)
      .set('pageSize', pageSize);

    if (sortBy) {
      params = params.set('sortBy', sortBy);
    }

    if (brand) {
      params = params.set('brand', brand);
    }

    if (category) {
      params = params.set('category', category);
    }

    if (searchTerm) {
      params = params.set('searchTerm', searchTerm);
    }

    return new Observable(observer => {
      this.http.get<ProductListItem[]>(this.productUrl, { params, observe: 'response' }).subscribe({
        next: response => {
          const totalCount = parseInt(response.headers.get('X-Total-Count') || '0', 10);
          observer.next({ data: response.body || [], totalCount });
          observer.complete();
        },
        error: error => observer.error(error)
      });
    });
  }

  // Gets a product by id
  getProductById(productId: number): Observable<ProductDetail> {
    return this.http.get<ProductDetail>(`${this.productUrl}/${productId}`);
  }

  // Gets all products for admin (supports paging and search)
  getAdminProducts(
    pageNumber: number = 1,
    pageSize: number = 50,
    sortBy?: string,
    brand?: string,
    category?: string,
    searchTerm?: string
  ): Observable<ProductAdminItem[]> {
    let params = new HttpParams()
      .set('pageNumber', pageNumber)
      .set('pageSize', pageSize);

    if (sortBy) {
      params = params.set('sortBy', sortBy);
    }

    if (brand) {
      params = params.set('brand', brand);
    }

    if (category) {
      params = params.set('category', category);
    }

    if (searchTerm) {
      params = params.set('searchTerm', searchTerm);
    }

    return this.http.get<ProductAdminItem[]>(`${this.productUrl}/admin`, { params });
  }

  // Gets all admin products with paging and total count
  getAdminProductsWithCount(
    pageNumber: number = 1,
    pageSize: number = 50,
    sortBy?: string,
    brand?: string,
    category?: string,
    searchTerm?: string
  ): Observable<PagedResponse<ProductAdminItem>> {
    let params = new HttpParams()
      .set('pageNumber', pageNumber)
      .set('pageSize', pageSize);

    if (sortBy) {
      params = params.set('sortBy', sortBy);
    }

    if (brand) {
      params = params.set('brand', brand);
    }

    if (category) {
      params = params.set('category', category);
    }

    if (searchTerm) {
      params = params.set('searchTerm', searchTerm);
    }

    return new Observable(observer => {
      this.http.get<ProductAdminItem[]>(`${this.productUrl}/admin`, { params, observe: 'response' }).subscribe({
        next: response => {
          const totalCount = parseInt(response.headers.get('X-Total-Count') || '0', 10);
          observer.next({ data: response.body || [], totalCount });
          observer.complete();
        },
        error: error => observer.error(error)
      });
    });
  }

  // Gets a single admin product by id
  getAdminProductById(productId: number): Observable<ProductAdminItem | null> {
    return this.http.get<ProductAdminItem>(`${this.productUrl}/${productId}`);
  }

  // Creates a new product
  createProduct(payload: FormData): Observable<ProductAdminItem> {
    return this.http.post<ProductAdminItem>(this.productUrl, payload);
  }

  // Updates an existing product
  updateProduct(productId: number, payload: FormData): Observable<ProductAdminItem> {
    return this.http.put<ProductAdminItem>(`${this.productUrl}/${productId}`, payload);
  }

  // Toggles a product active status
  toggleProductStatus(productId: number): Observable<void> {
    return this.http.patch<void>(`${this.productUrl}/${productId}/toggle-status`, {});
  }

  // Soft deletes a product
  deleteProduct(productId: number): Observable<void> {
    return this.http.delete<void>(`${this.productUrl}/${productId}`);
  }
}
