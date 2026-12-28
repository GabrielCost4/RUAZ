import { StatusOrder } from '../../../shared/enums/status-order.enum';
import { OrderItemResponse } from './order-item-response.model';
import { ShippingAddress } from './shipping-address.model';

export interface OrderResponse {
  id: string;
  userId: string;
  status: StatusOrder;
  totalAmount: number;
  createdAt: string;
  updatedAt: string | null;
  cancelledAt: string | null;
  shippingAddress?: ShippingAddress | null;
  items: OrderItemResponse[];
}
