import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { OrderHistoryOrder } from '../models/order-history-order.model';
import { OrderResponseDto } from '../models/order-response.model';
import { OrderAdmin } from '../models/order-admin.model';

export interface PagedOrderResponse<T> {
  data: T[];
  totalCount: number;
}

export interface CreateOrderRequest {
  shippingAddress: string;
  customerName: string;
  customerPhone: string;
  paymentMethod?: string;
  promoCode?: string | null;
}

// Handles order API calls
@Injectable({ providedIn: 'root' })
export class OrderService {
  private readonly orderUrl = '/api/orders';

  // Initializes a new instance of order service
  constructor(private readonly http: HttpClient) {}

  // Creates an order from the current cart
  createOrder(request: CreateOrderRequest): Observable<OrderResponseDto> {
    const payload: Record<string, unknown> = {
      ShippingAddress: request.shippingAddress,
      PaymentMethod: request.paymentMethod ?? 'Cash',
      CustomerName: request.customerName,
      CustomerPhone: request.customerPhone
    };

    if (request.promoCode !== undefined && request.promoCode !== null && request.promoCode !== '') {
      payload['PromoCode'] = request.promoCode;
    }

    return this.http.post<OrderResponseDto>(this.orderUrl, payload);
  }

  // Gets the current user's order history
  getMyOrders(): Observable<OrderHistoryOrder[]> {
    return this.http.get<OrderHistoryOrder[]>(`${this.orderUrl}/my-orders`);
  }

  // Gets the current user's order history with total count
  getMyOrdersWithCount(pageNumber: number, pageSize: number): Observable<PagedOrderResponse<OrderHistoryOrder>> {
    const params = {
      pageNumber,
      pageSize
    };

    return new Observable(observer => {
      this.http.get<OrderHistoryOrder[]>(`${this.orderUrl}/my-orders`, { params, observe: 'response' }).subscribe({
        next: response => {
          const totalCount = Number.parseInt(response.headers.get('X-Total-Count') || '0', 10);
          observer.next({ data: response.body || [], totalCount });
          observer.complete();
        },
        error: error => observer.error(error)
      });
    });
  }

  // Gets all orders for admin users
  getAllOrdersAdmin(): Observable<OrderAdmin[]> {
    return this.http.get<OrderAdmin[]>(`${this.orderUrl}/admin`);
  }

  // Gets all orders for admin users with total count
  getAllOrdersAdminWithCount(
    pageNumber: number,
    pageSize: number,
    sortBy?: string,
    sortOrder?: string
  ): Observable<PagedOrderResponse<OrderAdmin>> {
    const params: any = {
      pageNumber,
      pageSize
    };

    if (sortBy) params.sortBy = sortBy;
    if (sortOrder) params.sortOrder = sortOrder;

    return new Observable(observer => {
      this.http.get<OrderAdmin[]>(`${this.orderUrl}/admin`, { params, observe: 'response' }).subscribe({
        next: response => {
          const totalCount = Number.parseInt(response.headers.get('X-Total-Count') || '0', 10);
          observer.next({ data: response.body || [], totalCount });
          observer.complete();
        },
        error: error => observer.error(error)
      });
    });
  }

  // Gets a single order by id
  getOrderById(id: number): Observable<OrderHistoryOrder> {
    return this.http.get<OrderHistoryOrder>(`${this.orderUrl}/${id}`);
  }
}
