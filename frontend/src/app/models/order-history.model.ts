// Order history item details
export interface OrderHistoryItem {
  ProductId: number;
  Brand: string;
  ProductName: string;
  Quantity: number;
  UnitPriceAtPurchase: number;
  ImagePath: string;
}

// Order history order details
export interface OrderHistoryOrder {
  Id: number;
  OrderDate: string;
  TotalAmount: number;
  ShippingCost: number;
  ShippingAddress: string;
  PaymentMethod: string;
  PromoCodeApplied?: string | null;
  Items?: OrderHistoryItem[];
}
