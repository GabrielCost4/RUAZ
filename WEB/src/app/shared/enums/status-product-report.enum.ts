export enum StatusProductReport {
  Pending = 0,
  Resolved = 1,
  Dismissed = 2,
}

export const STATUS_PRODUCT_REPORT_LABELS: Record<StatusProductReport, string> = {
  [StatusProductReport.Pending]: 'Pendente',
  [StatusProductReport.Resolved]: 'Resolvida',
  [StatusProductReport.Dismissed]: 'Descartada',
};
