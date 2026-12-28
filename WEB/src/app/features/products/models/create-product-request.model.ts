import { ProductsCategory } from '../../../shared/enums/products-category.enum';
import { ProductSizeInput } from '../../../shared/models/product-size-input.model';

export interface CreateProductRequest {
  title: string;
  description: string;
  price: number;
  category: ProductsCategory;
  sizes: ProductSizeInput[];
  image?: File | null;
}
