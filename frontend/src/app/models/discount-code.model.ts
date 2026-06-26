// Discount code details
export interface DiscountCode {
  Id: number;
  Code: string;
  DiscountPercentage: number;
  ExpiryDate: string;
  IsActive: boolean;
  CanCumulate: boolean;
}
