// Product detail information
export interface ProductDetail {
  Id: number;
  SerialNumber: string;
  Name: string;
  Brand: string;
  Category: string;
  Description: string;
  Price: number;
  DiscountPercentage: number;
  StockQuantity: number;
  ImagePath: string;
  IsActive?: boolean;
}
