import { StatusProductReport } from '../../../shared/enums/status-product-report.enum';

export interface AdminReportFilterRequest {
  page?: number;
  pageSize?: number;
  status?: StatusProductReport | null;
}
