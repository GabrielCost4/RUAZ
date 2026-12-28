import { CreateOrderItemRequest } from './create-order-item-request.model';
import { ShippingAddress } from './shipping-address.model';

export interface CreateOrderRequest {
  items: CreateOrderItemRequest[];
  shippingAddress?: ShippingAddress | null;
}
