// Admin view of orders
export interface OrderAdmin {
  Id: number;
  UserId: number;
  UserEmail: string;
  OrderDate: string;
  TotalAmount: number;
  ShippingCost: number;
  PaymentMethod: string;
  CustomerName: string;
  CustomerPhone: string;
  PromoCodeApplied?: string | null;
}
