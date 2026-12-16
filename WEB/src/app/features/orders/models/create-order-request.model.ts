import { CreateOrderItemRequest } from './create-order-item-request.model';

export interface CreateOrderRequest {
  items: CreateOrderItemRequest[];
}
