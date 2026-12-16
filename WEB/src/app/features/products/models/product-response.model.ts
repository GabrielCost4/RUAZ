import { ProductsCategory } from '../../../shared/enums/products-category.enum';
import { StatusProduct } from '../../../shared/enums/status-product.enum';

export interface ProductResponse {
  id: string;
  title: string;
  description: string;
  price: number;
  stock: number;
  imageUrl?: string | null;
  ownerId: string;
  category: ProductsCategory;
  status: StatusProduct;
  createdAt: string;
  updatedAt?: string | null;
}
