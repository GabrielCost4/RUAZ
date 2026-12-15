namespace RUAZ.Application.Interfaces
{
    public interface IOrderDispatchSignal
    {
        void Notify();
        Task<bool> WaitAsync(TimeSpan timeout, CancellationToken cancellationToken = default);
    }
}
