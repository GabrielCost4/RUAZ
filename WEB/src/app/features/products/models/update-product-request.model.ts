import { ProductsCategory } from '../../../shared/enums/products-category.enum';
import { ProductSizeInput } from '../../../shared/models/product-size-input.model';

export interface UpdateProductRequest {
  title: string;
  description: string;
  price: number;
  category: ProductsCategory;
  sizes: ProductSizeInput[];
  imageUrl?: string | null;
}
