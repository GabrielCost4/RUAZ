import { ProductsCategory } from '../../../shared/enums/products-category.enum';
import { StatusProduct } from '../../../shared/enums/status-product.enum';
import { ProductSizeResponse } from '../../../shared/models/product-size-response.model';

export interface UserProductItem {
  id: string;
  title: string;
  description: string;
  price: number;
  stock: number;
  sizes: ProductSizeResponse[];
  imageUrl: string | null;
  ownerId: string;
  category: ProductsCategory;
  status: StatusProduct;
  createdAt: string;
  updatedAt: string | null;
}
