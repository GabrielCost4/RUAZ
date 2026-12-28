import { ProductReportReason } from '../../../shared/enums/product-report-reason.enum';

export interface CreateProductReportRequest {
  reason: ProductReportReason;
  details?: string | null;
}
