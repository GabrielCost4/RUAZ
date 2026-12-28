export interface OrderItemResponse {
  id: string;
  productId: string;
  productSizeId: string | null;
  size: string;
  productTitle: string;
  quantity: number;
  unitPrice: number;
  subtotal: number;
}
