using RUAZ.Application.Interfaces;

namespace RUAZ.Infrastructure.BackgroundServices
{
    public sealed class OrderDispatchSignal : IOrderDispatchSignal, IDisposable
    {
        private readonly SemaphoreSlim _signal = new(0, 1);

        public void Notify()
        {
            if (_signal.CurrentCount == 0)
            {
                try
                {
                    _signal.Release();
                }
                catch (SemaphoreFullException)
                {
                }
            }
        }

        public Task<bool> WaitAsync(TimeSpan timeout, CancellationToken cancellationToken = default)
        {
            return _signal.WaitAsync(timeout, cancellationToken);
        }

        public void Dispose()
        {
            _signal.Dispose();
        }
    }
}
