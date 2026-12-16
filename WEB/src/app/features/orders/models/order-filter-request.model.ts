import { StatusOrder } from '../../../shared/enums/status-order.enum';

export interface OrderFilterRequest {
  page?: number;
  pageSize?: number;
  status?: StatusOrder | null;
}
