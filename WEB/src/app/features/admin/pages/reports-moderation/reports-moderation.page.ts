import { DatePipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { extractApiErrorMessage } from '../../../../core/utils/api-error.util';
import { AnimateIconComponent } from '../../../../shared/components/animate-icon/animate-icon.component';
import {
  PRODUCT_REPORT_REASON_LABELS,
  ProductReportReason,
} from '../../../../shared/enums/product-report-reason.enum';
import {
  STATUS_PRODUCT_REPORT_LABELS,
  StatusProductReport,
} from '../../../../shared/enums/status-product-report.enum';
import { AdminReportItem } from '../../models/admin-report-item.model';
import { AdminReportsApiService } from '../../services/admin-reports-api.service';

@Component({
  selector: 'app-reports-moderation-page',
  standalone: true,
  imports: [DatePipe, RouterLink, AnimateIconComponent],
  templateUrl: './reports-moderation.page.html',
  styleUrl: './reports-moderation.page.scss',
})
export class ReportsModerationPage implements OnInit {
  private readonly adminReportsApi = inject(AdminReportsApiService);

  readonly statuses = StatusProductReport;
  readonly reports = signal<AdminReportItem[]>([]);
  readonly loading = signal(false);
  readonly processingId = signal<string | null>(null);
  readonly selectedStatus = signal<StatusProductReport | null>(StatusProductReport.Pending);
  readonly page = signal(1);
  readonly totalPages = signal(1);
  readonly totalCount = signal(0);
  readonly errorMessage = signal<string | null>(null);
  readonly feedbackMessage = signal<string | null>(null);

  ngOnInit(): void {
    this.loadReports();
  }

  loadReports(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.adminReportsApi
      .getAll({
        page: this.page(),
        pageSize: 20,
        status: this.selectedStatus(),
      })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (result) => {
          this.reports.set(result.items ?? []);
          this.totalCount.set(result.totalCount ?? 0);
          this.totalPages.set(Math.max(1, result.totalPages ?? 1));
        },
        error: (err: unknown) => {
          this.errorMessage.set(
            extractApiErrorMessage(err, 'Não foi possível carregar as denúncias.')
          );
        },
      });
  }

  setStatus(status: StatusProductReport | null): void {
    this.selectedStatus.set(status);
    this.page.set(1);
    this.loadReports();
  }

  changePage(nextPage: number): void {
    if (nextPage < 1 || nextPage > this.totalPages()) {
      return;
    }

    this.page.set(nextPage);
    this.loadReports();
  }

  dismissReport(report: AdminReportItem): void {
    this.processingId.set(report.id);
    this.errorMessage.set(null);
    this.feedbackMessage.set(null);

    this.adminReportsApi
      .dismiss(report.id)
      .pipe(finalize(() => this.processingId.set(null)))
      .subscribe({
        next: () => {
          this.feedbackMessage.set(`Denúncia de "${report.productTitle}" descartada.`);
          this.loadReports();
        },
        error: (err: unknown) => {
          this.errorMessage.set(extractApiErrorMessage(err, 'Erro ao descartar denúncia.'));
        },
      });
  }

  resolveAndDelete(report: AdminReportItem): void {
    this.processingId.set(report.id);
    this.errorMessage.set(null);
    this.feedbackMessage.set(null);

    this.adminReportsApi
      .resolveAndDeleteProduct(report.id)
      .pipe(finalize(() => this.processingId.set(null)))
      .subscribe({
        next: () => {
          this.feedbackMessage.set(
            `Produto "${report.productTitle}" removido e denúncias resolvidas.`
          );
          this.loadReports();
        },
        error: (err: unknown) => {
          this.errorMessage.set(
            extractApiErrorMessage(err, 'Erro ao remover o produto denunciado.')
          );
        },
      });
  }

  reasonLabel(reason: ProductReportReason): string {
    return PRODUCT_REPORT_REASON_LABELS[reason] ?? 'Outro motivo';
  }

  statusLabel(status: StatusProductReport): string {
    return STATUS_PRODUCT_REPORT_LABELS[status] ?? 'Pendente';
  }
}
