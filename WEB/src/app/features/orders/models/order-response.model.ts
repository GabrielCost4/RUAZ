import { StatusOrder } from '../../../shared/enums/status-order.enum';
import { OrderItemResponse } from './order-item-response.model';

export interface OrderResponse {
  id: string;
  userId: string;
  status: StatusOrder;
  totalAmount: number;
  createdAt: string;
  updatedAt?: string | null;
  cancelledAt?: string | null;
  items: OrderItemResponse[];
}
