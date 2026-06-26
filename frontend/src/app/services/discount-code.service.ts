import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { DiscountCode } from '../models/discount-code.model';

export interface PagedDiscountCodesResponse {
  data: DiscountCode[];
  totalCount: number;
}

export interface DiscountCodeUpsertRequest {
  Code: string;
  DiscountPercentage: number;
  ExpiryDate: string;
  IsActive: boolean;
  CanCumulate: boolean;
}

// Handles discount code API calls for admin
@Injectable({ providedIn: 'root' })
export class DiscountCodeService {
  private readonly apiUrl = '/api/discountcodes';

  constructor(private readonly http: HttpClient) {}

  // Gets all discount codes for admin
  getAdminCodesWithCount(
    pageNumber: number,
    pageSize: number,
    sortBy?: string,
    sortOrder?: string
  ): Observable<PagedDiscountCodesResponse> {
    const params: any = {
      pageNumber,
      pageSize
    };

    if (sortBy) params.sortBy = sortBy;
    if (sortOrder) params.sortOrder = sortOrder;

    return new Observable(observer => {
      this.http.get<DiscountCode[]>(this.apiUrl, { params, observe: 'response' }).subscribe({
        next: response => {
          const totalCount = Number.parseInt(response.headers.get('X-Total-Count') || '0', 10);
          observer.next({ data: response.body || [], totalCount });
          observer.complete();
        },
        error: error => observer.error(error)
      });
    });
  }

  // Toggles a discount code's active status
  toggleCode(id: number): Observable<void> {
    return this.http.patch<void>(`${this.apiUrl}/${id}/toggle-status`, {});
  }

  // Creates a new promo code
  createPromoCode(payload: DiscountCodeUpsertRequest): Observable<DiscountCode> {
    return this.http.post<DiscountCode>(this.apiUrl, payload);
  }

  // Updates an existing promo code
  updatePromoCode(id: number, payload: DiscountCodeUpsertRequest): Observable<DiscountCode> {
    return this.http.put<DiscountCode>(`${this.apiUrl}/${id}`, payload);
  }

  // Gets a single promo code by ID for admin
  getAdminCodeById(id: number): Observable<DiscountCode> {
    return this.http.get<DiscountCode>(`${this.apiUrl}/${id}`);
  }
}
