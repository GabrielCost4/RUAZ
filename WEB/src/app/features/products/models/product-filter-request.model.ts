import { ProductsCategory } from '../../../shared/enums/products-category.enum';
import { StatusProduct } from '../../../shared/enums/status-product.enum';

export interface ProductFilterRequest {
  page?: number;
  pageSize?: number;
  category?: ProductsCategory | null;
  status?: StatusProduct | null;
  search?: string | null;
}
