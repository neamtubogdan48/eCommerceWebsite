import { OrderHistoryItem } from './order-history-item.model';

// Represents a single order in the user's order history
export interface OrderHistoryOrder {
  Id: number;
  OrderDate: string;
  TotalAmount: number;
  ShippingCost: number;
  ShippingAddress: string;
  CustomerName: string;
  CustomerPhone: string;
  PaymentMethod: string;
  PromoCodeApplied?: string | null;
  Items: OrderHistoryItem[];
}
