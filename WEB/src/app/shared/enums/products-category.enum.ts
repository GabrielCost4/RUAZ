export enum ProductsCategory {
  Sportive = 0,
  Fashion = 1,
  Streetwear = 2,
}

export const PRODUCTS_CATEGORY_LABELS: Record<ProductsCategory, string> = {
  [ProductsCategory.Sportive]: 'Sportive',
  [ProductsCategory.Fashion]: 'Fashion',
  [ProductsCategory.Streetwear]: 'Streetwear',
};
