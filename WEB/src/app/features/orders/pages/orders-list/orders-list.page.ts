import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { extractApiErrorMessage } from '../../../../core/utils/api-error.util';
import { AnimateIconComponent } from '../../../../shared/components/animate-icon/animate-icon.component';
import { StatusOrder } from '../../../../shared/enums/status-order.enum';
import { OrderResponse } from '../../models/order-response.model';
import { OrdersApiService } from '../../services/orders-api.service';

@Component({
  selector: 'app-orders-list-page',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, ReactiveFormsModule, RouterLink, AnimateIconComponent],
  templateUrl: './orders-list.page.html',
  styleUrl: './orders-list.page.scss',
})
export class OrdersListPage implements OnInit {
  private readonly ordersApi = inject(OrdersApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly fb = inject(FormBuilder);

  readonly statuses = StatusOrder;
  readonly orders = signal<OrderResponse[]>([]);
  readonly loading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly feedbackMessage = signal<string | null>(null);
  readonly selectedStatus = signal<StatusOrder | null>(null);
  readonly cancellingId = signal<string | null>(null);

  readonly quickBuyProductId = signal<string | null>(null);
  readonly quickBuyTitle = signal<string>('');
  readonly quickBuyPrice = signal<number>(0);
  readonly creatingOrder = signal(false);

  readonly orderForm = this.fb.nonNullable.group({
    quantity: [1, [Validators.required, Validators.min(1), Validators.max(1000)]],
  });

  readonly confirmedCount = computed(
    () => this.orders().filter((order) => order.status === StatusOrder.Confirmed).length
  );

  readonly cancelledCount = computed(
    () => this.orders().filter((order) => order.status === StatusOrder.Cancelled).length
  );

  ngOnInit(): void {
    const query = this.route.snapshot.queryParamMap;
    const productId = query.get('productId');

    if (productId) {
      this.quickBuyProductId.set(productId);
      this.quickBuyTitle.set(query.get('title') ?? 'Produto selecionado');
      this.quickBuyPrice.set(Number(query.get('price') ?? 0));
    }

    this.loadOrders();
  }

  quickBuyTotal(): number {
    const qty = Number(this.orderForm.controls.quantity.value) || 1;
    return this.quickBuyPrice() * Math.max(1, qty);
  }

  loadOrders(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.ordersApi
      .getAll({ page: 1, pageSize: 20, status: this.selectedStatus() })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (result) => this.orders.set(result.items),
        error: (err: unknown) => {
          this.errorMessage.set(extractApiErrorMessage(err, 'Erro ao carregar seus pedidos.'));
        },
      });
  }

  setStatus(status: StatusOrder | null): void {
    this.selectedStatus.set(status);
    this.loadOrders();
  }

  confirmQuickBuy(): void {
    const productId = this.quickBuyProductId();
    if (!productId || this.orderForm.invalid) {
      return;
    }

    this.creatingOrder.set(true);
    this.errorMessage.set(null);
    this.feedbackMessage.set(null);

    this.ordersApi
      .create({
        items: [{ productId, quantity: this.orderForm.controls.quantity.value }],
      })
      .pipe(finalize(() => this.creatingOrder.set(false)))
      .subscribe({
        next: (created) => {
          this.feedbackMessage.set(
            `Pedido #${created.id.slice(0, 8).toUpperCase()} confirmado com sucesso!`
          );
          this.clearQuickBuy();
          this.loadOrders();
        },
        error: (err: unknown) => {
          this.errorMessage.set(
            extractApiErrorMessage(err, 'Não foi possível finalizar o pedido.')
          );
        },
      });
  }

  clearQuickBuy(): void {
    this.quickBuyProductId.set(null);
    this.orderForm.reset({ quantity: 1 });
  }

  cancelOrder(id: string): void {
    this.cancellingId.set(id);
    this.errorMessage.set(null);
    this.feedbackMessage.set(null);

    this.ordersApi
      .cancel(id)
      .pipe(finalize(() => this.cancellingId.set(null)))
      .subscribe({
        next: () => {
          this.feedbackMessage.set('Pedido cancelado e estoque devolvido.');
          this.loadOrders();
        },
        error: (err: unknown) => {
          this.errorMessage.set(extractApiErrorMessage(err, 'Erro ao cancelar o pedido.'));
        },
      });
  }
}
