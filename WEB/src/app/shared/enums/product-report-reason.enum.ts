export enum ProductReportReason {
  InappropriateContent = 0,
  Counterfeit = 1,
  Fraud = 2,
  WrongCategory = 3,
  Other = 4,
}

export const PRODUCT_REPORT_REASON_LABELS: Record<ProductReportReason, string> = {
  [ProductReportReason.InappropriateContent]: 'Conteúdo impróprio',
  [ProductReportReason.Counterfeit]: 'Produto falsificado',
  [ProductReportReason.Fraud]: 'Suspeita de fraude / golpe',
  [ProductReportReason.WrongCategory]: 'Categoria incorreta',
  [ProductReportReason.Other]: 'Outro motivo',
};
