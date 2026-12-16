import { ProductsCategory } from '../../../shared/enums/products-category.enum';

export interface CreateProductRequest {
  title: string;
  description: string;
  price: number;
  stock: number;
  category: ProductsCategory;
  image?: File | null;
}
