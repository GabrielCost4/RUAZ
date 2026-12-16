import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { finalize } from 'rxjs';
import { extractApiErrorMessage } from '../../../../core/utils/api-error.util';
import { AnimateIconComponent } from '../../../../shared/components/animate-icon/animate-icon.component';
import { StatusOrder } from '../../../../shared/enums/status-order.enum';
import { OrderResponse } from '../../models/order-response.model';
import { OrdersApiService } from '../../services/orders-api.service';

@Component({
  selector: 'app-orders-list-page',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, ReactiveFormsModule, AnimateIconComponent],
  template: `
    <section class="space-y-8">
      <div class="flex flex-col justify-between gap-4 border border-grind bg-concrete p-6 sm:flex-row sm:items-end">
        <div>
          <span class="font-mono text-xs uppercase tracking-[0.2em] text-volt">Checkout &amp; Histórico</span>
          <h1 class="mt-1 font-display text-3xl font-extrabold uppercase text-chalk">Meus Pedidos</h1>
        </div>

        <div class="flex gap-2 font-mono text-xs">
          <button
            type="button"
            (click)="setStatus(null)"
            [class]="selectedStatus() === null ? 'bg-volt text-asphalt' : 'border border-grind text-muted hover:text-chalk'"
            class="cursor-pointer px-3 py-2 font-bold uppercase"
          >
            Todos
          </button>
          <button
            type="button"
            (click)="setStatus(statuses.Confirmed)"
            [class]="selectedStatus() === statuses.Confirmed ? 'bg-volt text-asphalt' : 'border border-grind text-muted hover:text-chalk'"
            class="cursor-pointer px-3 py-2 font-bold uppercase"
          >
            Confirmados
          </button>
          <button
            type="button"
            (click)="setStatus(statuses.Cancelled)"
            [class]="selectedStatus() === statuses.Cancelled ? 'bg-flare text-asphalt' : 'border border-grind text-muted hover:text-chalk'"
            class="cursor-pointer px-3 py-2 font-bold uppercase"
          >
            Cancelados
          </button>
        </div>
      </div>

      @if (quickBuyProductId()) {
        <div class="border border-volt/60 bg-concrete p-6">
          <div class="flex flex-col justify-between gap-4 sm:flex-row sm:items-center">
            <div>
              <span class="font-mono text-[11px] uppercase tracking-[0.2em] text-volt">COMPRA RÁPIDA // TRANSAÇÃO ATÔMICA</span>
              <h2 class="mt-1 font-display text-xl font-bold uppercase text-chalk">
                {{ quickBuyTitle() }}
              </h2>
              <p class="mt-0.5 font-mono text-xs text-muted">
                PREÇO UNITÁRIO: {{ quickBuyPrice() | currency: 'BRL' : 'symbol' : '1.2-2' }}
              </p>
            </div>

            <form [formGroup]="orderForm" (ngSubmit)="confirmQuickBuy()" class="flex items-end gap-3">
              <div>
                <label for="quantity" class="mb-1 block font-mono text-[10px] uppercase tracking-wider text-muted">
                  Qtd.
                </label>
                <input
                  id="quantity"
                  type="number"
                  min="1"
                  max="1000"
                  formControlName="quantity"
                  class="w-24 border border-grind bg-asphalt px-3 py-2.5 font-mono text-sm text-chalk focus:border-volt focus:outline-none"
                />
              </div>

              <button
                type="submit"
                [disabled]="creatingOrder()"
                class="group inline-flex cursor-pointer items-center gap-2 bg-volt px-5 py-2.5 font-mono text-xs font-bold uppercase tracking-wider text-asphalt hover:bg-volt-dim disabled:opacity-60"
              >
                @if (creatingOrder()) {
                  <app-animate-icon name="loader" [size]="15" />
                  Processando...
                } @else {
                  <app-animate-icon name="check" [size]="15" />
                  Confirmar pedido
                }
              </button>

              <button
                type="button"
                (click)="clearQuickBuy()"
                class="cursor-pointer border border-grind px-3 py-2.5 text-muted hover:text-chalk"
              >
                <app-animate-icon name="x" [size]="15" />
              </button>
            </form>
          </div>
        </div>
      }

      @if (feedbackMessage()) {
        <div class="border border-volt/50 bg-volt/10 px-4 py-3 text-sm text-volt">
          {{ feedbackMessage() }}
        </div>
      }

      @if (errorMessage()) {
        <div class="border border-flare/60 bg-flare/10 px-4 py-3 text-sm text-flare">
          {{ errorMessage() }}
        </div>
      }

      @if (loading()) {
        <div class="space-y-4">
          @for (slot of [1, 2, 3]; track slot) {
            <div class="h-36 animate-pulse border border-grind bg-concrete"></div>
          }
        </div>
      } @else if (orders().length === 0) {
        <div class="flex flex-col items-center justify-center border border-dashed border-grind bg-concrete/60 px-6 py-16 text-center">
          <span class="flex h-12 w-12 items-center justify-center border border-grind bg-asphalt text-muted">
            <app-animate-icon name="box" [size]="22" />
          </span>
          <h3 class="mt-4 font-display text-lg font-bold uppercase text-chalk">Nenhum pedido por aqui</h3>
          <p class="mt-1 text-xs text-muted">
            Explore o catálogo de Drops para garantir sua primeira peça.
          </p>
        </div>
      } @else {
        <div class="space-y-4">
          @for (order of orders(); track order.id) {
            <article class="border border-grind bg-concrete p-6">
              <div class="flex flex-wrap items-center justify-between gap-3 border-b border-grind pb-4">
                <div>
                  <span class="font-mono text-xs text-muted">PEDIDO #{{ order.id.slice(0, 8).toUpperCase() }}</span>
                  <span class="ml-3 font-mono text-xs text-muted">
                    {{ order.createdAt | date: 'dd/MM/yyyy HH:mm' }}
                  </span>
                </div>

                <div class="flex items-center gap-3">
                  <span
                    [class]="
                      order.status === statuses.Confirmed
                        ? 'bg-volt/15 text-volt border border-volt/40'
                        : 'bg-flare/15 text-flare border border-flare/40'
                    "
                    class="px-2.5 py-1 font-mono text-[11px] font-bold uppercase tracking-wider"
                  >
                    {{ order.status === statuses.Confirmed ? 'Confirmado' : 'Cancelado' }}
                  </span>

                  @if (order.status === statuses.Confirmed) {
                    <button
                      type="button"
                      [disabled]="cancellingId() === order.id"
                      (click)="cancelOrder(order.id)"
                      class="cursor-pointer border border-grind px-3 py-1 font-mono text-[11px] font-semibold uppercase tracking-wider text-muted transition-colors hover:border-flare hover:text-flare disabled:opacity-50"
                    >
                      {{ cancellingId() === order.id ? 'Cancelando...' : 'Cancelar pedido' }}
                    </button>
                  }
                </div>
              </div>

              <ul class="divide-y divide-grind/60 py-2">
                @for (item of order.items; track item.id) {
                  <li class="flex items-center justify-between py-2.5 text-sm">
                    <div>
                      <span class="font-semibold text-chalk">{{ item.productTitle }}</span>
                      <span class="ml-2 font-mono text-xs text-muted">x{{ item.quantity }}</span>
                    </div>
                    <span class="font-mono text-xs text-chalk">
                      {{ item.subtotal | currency: 'BRL' : 'symbol' : '1.2-2' }}
                    </span>
                  </li>
                }
              </ul>

              <div class="flex items-center justify-between border-t border-grind pt-4">
                <span class="font-mono text-xs uppercase tracking-wider text-muted">Total do pedido</span>
                <span class="font-mono text-lg font-bold text-volt">
                  {{ order.totalAmount | currency: 'BRL' : 'symbol' : '1.2-2' }}
                </span>
              </div>
            </article>
          }
        </div>
      }
    </section>
  `,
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
          this.feedbackMessage.set(`Pedido #${created.id.slice(0, 8).toUpperCase()} confirmado com sucesso!`);
          this.clearQuickBuy();
          this.loadOrders();
        },
        error: (err: unknown) => {
          this.errorMessage.set(extractApiErrorMessage(err, 'Não foi possível finalizar o pedido.'));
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
