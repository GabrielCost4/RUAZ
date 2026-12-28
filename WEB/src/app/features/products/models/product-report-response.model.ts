import { ProductReportReason } from '../../../shared/enums/product-report-reason.enum';
import { StatusProductReport } from '../../../shared/enums/status-product-report.enum';

export interface ProductReportResponse {
  id: string;
  productId: string;
  productTitle: string;
  reporterUserId: string;
  reason: ProductReportReason;
  details: string;
  status: StatusProductReport;
  createdAt: string;
  reviewedAt: string | null;
}
