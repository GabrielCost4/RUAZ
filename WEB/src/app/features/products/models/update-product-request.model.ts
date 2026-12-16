import { ProductsCategory } from '../../../shared/enums/products-category.enum';

export interface UpdateProductRequest {
  title: string;
  description: string;
  price: number;
  stock: number;
  category: ProductsCategory;
  imageUrl?: string | null;
}
