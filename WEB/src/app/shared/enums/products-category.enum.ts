export enum ProductsCategory {
  Camisetas = 0,
  Moletons = 1,
  Calcas = 2,
  Jaquetas = 3,
  Tenis = 4,
  Bones = 5,
  Correntes = 6,
  Acessorios = 7,
}

export const PRODUCTS_CATEGORY_LABELS: Record<ProductsCategory, string> = {
  [ProductsCategory.Camisetas]: 'Camisetas',
  [ProductsCategory.Moletons]: 'Moletons',
  [ProductsCategory.Calcas]: 'Calças',
  [ProductsCategory.Jaquetas]: 'Jaquetas',
  [ProductsCategory.Tenis]: 'Tênis',
  [ProductsCategory.Bones]: 'Bonés',
  [ProductsCategory.Correntes]: 'Correntes',
  [ProductsCategory.Acessorios]: 'Acessórios',
};

export const PRODUCTS_CATEGORY_OPTIONS: ReadonlyArray<{ value: ProductsCategory; label: string }> = [
  { value: ProductsCategory.Camisetas, label: 'Camisetas' },
  { value: ProductsCategory.Moletons, label: 'Moletons' },
  { value: ProductsCategory.Calcas, label: 'Calças' },
  { value: ProductsCategory.Jaquetas, label: 'Jaquetas' },
  { value: ProductsCategory.Tenis, label: 'Tênis' },
  { value: ProductsCategory.Bones, label: 'Bonés' },
  { value: ProductsCategory.Correntes, label: 'Correntes' },
  { value: ProductsCategory.Acessorios, label: 'Acessórios' },
];

export const PRODUCTS_CATEGORY_SIZES: Record<ProductsCategory, ReadonlyArray<string>> = {
  [ProductsCategory.Camisetas]: ['PP', 'P', 'M', 'G', 'GG', 'XG'],
  [ProductsCategory.Moletons]: ['PP', 'P', 'M', 'G', 'GG', 'XG'],
  [ProductsCategory.Jaquetas]: ['PP', 'P', 'M', 'G', 'GG', 'XG'],
  [ProductsCategory.Calcas]: ['P', 'M', 'G', 'GG', '36', '38', '40', '42', '44', '46'],
  [ProductsCategory.Tenis]: ['36', '37', '38', '39', '40', '41', '42', '43', '44'],
  [ProductsCategory.Bones]: ['Único'],
  [ProductsCategory.Correntes]: ['Único'],
  [ProductsCategory.Acessorios]: ['Único'],
};
