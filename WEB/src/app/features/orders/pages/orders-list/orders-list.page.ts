import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, computed, HostListener, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { extractApiErrorMessage } from '../../../../core/utils/api-error.util';
import { AnimateIconComponent } from '../../../../shared/components/animate-icon/animate-icon.component';
import { StatusOrder } from '../../../../shared/enums/status-order.enum';
import { OrderResponse } from '../../models/order-response.model';
import { ShippingAddress } from '../../models/shipping-address.model';
import { AddressesApiService } from '../../services/addresses-api.service';
import { OrdersApiService } from '../../services/orders-api.service';

const SHIPPING_STORAGE_KEY = 'ruaz.shipping_address.v1';

@Component({
  selector: 'app-orders-list-page',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, ReactiveFormsModule, RouterLink, AnimateIconComponent],
  templateUrl: './orders-list.page.html',
  styleUrl: './orders-list.page.scss',
})
export class OrdersListPage implements OnInit {
  private readonly ordersApi = inject(OrdersApiService);
  private readonly addressesApi = inject(AddressesApiService);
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
  readonly quickBuyProductSizeId = signal<string | null>(null);
  readonly quickBuySize = signal<string>('');
  readonly quickBuyTitle = signal<string>('');
  readonly quickBuyPrice = signal<number>(0);
  readonly creatingOrder = signal(false);

  readonly lookingUpCep = signal(false);
  readonly cepError = signal<string | null>(null);
  readonly paymentSuccessOrder = signal<OrderResponse | null>(null);

  readonly orderForm = this.fb.nonNullable.group({
    quantity: [1, [Validators.required, Validators.min(1), Validators.max(1000)]],
    zipCode: ['', [Validators.required, Validators.minLength(8)]],
    street: ['', [Validators.required, Validators.maxLength(200)]],
    number: ['', [Validators.required, Validators.maxLength(20)]],
    complement: ['', [Validators.maxLength(120)]],
    neighborhood: ['', [Validators.required, Validators.maxLength(120)]],
    city: ['', [Validators.required, Validators.maxLength(120)]],
    state: ['', [Validators.required, Validators.minLength(2), Validators.maxLength(2)]],
  });

  readonly confirmedCount = computed(
    () => this.orders().filter((order) => order.status === StatusOrder.Confirmed).length
  );

  readonly cancelledCount = computed(
    () => this.orders().filter((order) => order.status === StatusOrder.Cancelled).length
  );

  ngOnInit(): void {
    this.restoreSavedShippingAddress();

    const query = this.route.snapshot.queryParamMap;
    const productId = query.get('productId');
    const productSizeId = query.get('productSizeId');

    if (productId && productSizeId) {
      this.quickBuyProductId.set(productId);
      this.quickBuyProductSizeId.set(productSizeId);
      this.quickBuySize.set(query.get('size') ?? '');
      this.quickBuyTitle.set(query.get('title') ?? 'Produto selecionado');
      this.quickBuyPrice.set(Number(query.get('price') ?? 0));
    }

    this.loadOrders();
  }

  @HostListener('document:keydown.escape')
  onEscapeKey(): void {
    if (this.paymentSuccessOrder()) {
      this.closePaymentModal();
    }
  }

  quickBuyTotal(): number {
    const qty = Number(this.orderForm.controls.quantity.value) || 1;
    return this.quickBuyPrice() * Math.max(1, qty);
  }

  onCepInput(): void {
    this.cepError.set(null);
    const digits = this.orderForm.controls.zipCode.value.replace(/\D/g, '');
    if (digits.length === 8) {
      this.lookupCep();
    }
  }

  lookupCep(): void {
    const digits = this.orderForm.controls.zipCode.value.replace(/\D/g, '');
    if (digits.length !== 8) {
      this.cepError.set('Informe um CEP com 8 dígitos.');
      return;
    }

    this.lookingUpCep.set(true);
    this.cepError.set(null);

    this.addressesApi
      .lookupCep(digits)
      .pipe(finalize(() => this.lookingUpCep.set(false)))
      .subscribe({
        next: (address) => {
          this.orderForm.patchValue({
            zipCode: this.formatCep(address.cep),
            street: address.street,
            neighborhood: address.neighborhood,
            city: address.city,
            state: address.state,
          });
        },
        error: (err: unknown) => {
          this.cepError.set(extractApiErrorMessage(err, 'CEP não encontrado.'));
        },
      });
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
    const productSizeId = this.quickBuyProductSizeId();
    if (!productId || !productSizeId) {
      return;
    }

    if (this.orderForm.invalid) {
      this.orderForm.markAllAsTouched();
      this.errorMessage.set('Preencha o endereço de entrega e a quantidade antes de confirmar.');
      return;
    }

    const raw = this.orderForm.getRawValue();
    const shippingAddress: ShippingAddress = {
      zipCode: raw.zipCode.replace(/\D/g, ''),
      street: raw.street.trim(),
      number: raw.number.trim(),
      complement: raw.complement.trim() || null,
      neighborhood: raw.neighborhood.trim(),
      city: raw.city.trim(),
      state: raw.state.trim().toUpperCase(),
    };

    this.persistShippingAddress(shippingAddress);

    this.creatingOrder.set(true);
    this.errorMessage.set(null);
    this.feedbackMessage.set(null);

    this.ordersApi
      .create({
        items: [
          {
            productId,
            productSizeId,
            quantity: raw.quantity,
          },
        ],
        shippingAddress,
      })
      .pipe(finalize(() => this.creatingOrder.set(false)))
      .subscribe({
        next: (created) => {
          this.clearQuickBuy();
          this.paymentSuccessOrder.set(created);
          this.loadOrders();
        },
        error: (err: unknown) => {
          this.errorMessage.set(
            extractApiErrorMessage(err, 'Não foi possível finalizar o pedido.')
          );
        },
      });
  }

  closePaymentModal(): void {
    this.paymentSuccessOrder.set(null);
  }

  clearQuickBuy(): void {
    this.quickBuyProductId.set(null);
    this.quickBuyProductSizeId.set(null);
    this.quickBuySize.set('');
    this.orderForm.patchValue({ quantity: 1 });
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

  formatCep(zipCode: string): string {
    const digits = (zipCode ?? '').replace(/\D/g, '');
    if (digits.length === 8) {
      return `${digits.slice(0, 5)}-${digits.slice(5)}`;
    }
    return zipCode;
  }

  private restoreSavedShippingAddress(): void {
    if (typeof localStorage === 'undefined') {
      return;
    }

    try {
      const raw = localStorage.getItem(SHIPPING_STORAGE_KEY);
      if (!raw) {
        return;
      }

      const saved = JSON.parse(raw) as Partial<ShippingAddress>;
      this.orderForm.patchValue({
        zipCode: saved.zipCode ? this.formatCep(saved.zipCode) : '',
        street: saved.street ?? '',
        number: saved.number ?? '',
        complement: saved.complement ?? '',
        neighborhood: saved.neighborhood ?? '',
        city: saved.city ?? '',
        state: saved.state ?? '',
      });
    } catch {
      localStorage.removeItem(SHIPPING_STORAGE_KEY);
    }
  }

  private persistShippingAddress(address: ShippingAddress): void {
    if (typeof localStorage !== 'undefined') {
      localStorage.setItem(SHIPPING_STORAGE_KEY, JSON.stringify(address));
    }
  }
}
