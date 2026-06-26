// Represents a single item in an order history entry
export interface OrderHistoryItem {
  ProductId: number;
  Brand: string;
  ProductName: string;
  Quantity: number;
  UnitPriceAtPurchase: number;
  ImagePath: string;
}
