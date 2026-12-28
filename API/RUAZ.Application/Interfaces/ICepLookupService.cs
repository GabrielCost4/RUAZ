using RUAZ.Application.Contracts;

namespace RUAZ.Application.Interfaces
{
    public interface ICepLookupService
    {
        Task<CepAddressResponse?> GetByCepAsync(string cep, CancellationToken cancellationToken = default);
    }
}
