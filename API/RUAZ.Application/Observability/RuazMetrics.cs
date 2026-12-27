using System.Diagnostics.Metrics;

namespace RUAZ.Application.Observability
{
    public sealed class RuazMetrics : IDisposable
    {
        public const string MeterName = "RUAZ.Application";

        private readonly Meter _meter;
        private readonly Counter<long> _ordersCreated;
        private readonly Counter<long> _ordersCancelled;
        private readonly Counter<long> _stockConflicts;
        private readonly Histogram<double> _orderTransactionDurationMs;
        private readonly Counter<long> _dispatchItemsProcessed;
        private readonly Histogram<double> _dispatchBatchDurationMs;

        public RuazMetrics()
        {
            _meter = new Meter(MeterName, "1.0.0");

            _ordersCreated = _meter.CreateCounter<long>(
                "ruaz.orders.created",
                unit: "{order}",
                description: "Total de pedidos criados com sucesso.");

            _ordersCancelled = _meter.CreateCounter<long>(
                "ruaz.orders.cancelled",
                unit: "{order}",
                description: "Total de pedidos cancelados com sucesso.");

            _stockConflicts = _meter.CreateCounter<long>(
                "ruaz.orders.stock_conflicts",
                unit: "{conflict}",
                description: "Total de conflitos de estoque insuficiente ao criar pedidos.");

            _orderTransactionDurationMs = _meter.CreateHistogram<double>(
                "ruaz.orders.transaction.duration",
                unit: "ms",
                description: "Duração da transação de pedidos no banco de dados.");

            _dispatchItemsProcessed = _meter.CreateCounter<long>(
                "ruaz.dispatch.items_processed",
                unit: "{item}",
                description: "Total de itens da fila de despacho processados por resultado.");

            _dispatchBatchDurationMs = _meter.CreateHistogram<double>(
                "ruaz.dispatch.batch.duration",
                unit: "ms",
                description: "Duração do processamento de um lote da fila de pedidos.");
        }

        public void RecordOrderCreated()
        {
            _ordersCreated.Add(1);
        }

        public void RecordOrderCancelled()
        {
            _ordersCancelled.Add(1);
        }

        public void RecordStockConflict()
        {
            _stockConflicts.Add(1);
        }

        public void RecordOrderTransactionDuration(string operation, double durationMs)
        {
            _orderTransactionDurationMs.Record(
                durationMs,
                new KeyValuePair<string, object?>("operation", operation));
        }

        public void RecordDispatchItemProcessed(string outcome)
        {
            _dispatchItemsProcessed.Add(
                1,
                new KeyValuePair<string, object?>("outcome", outcome));
        }

        public void RecordDispatchBatchDuration(double durationMs, int itemCount)
        {
            _dispatchBatchDurationMs.Record(
                durationMs,
                new KeyValuePair<string, object?>("batch.size", itemCount));
        }

        public void Dispose()
        {
            _meter.Dispose();
        }
    }
}
