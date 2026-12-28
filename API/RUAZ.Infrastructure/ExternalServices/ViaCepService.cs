using System.Net.Http.Json;
using Microsoft.Extensions.Caching.Memory;
using RUAZ.Application.Contracts;
using RUAZ.Application.ExceptionsAPI;
using RUAZ.Application.Interfaces;

namespace RUAZ.Infrastructure.ExternalServices
{
    public class ViaCepService(
        HttpClient httpClient,
        IMemoryCache memoryCache
    ) : ICepLookupService
    {
        private static readonly TimeSpan CacheAbsoluteTtl = TimeSpan.FromHours(24);
        private static readonly TimeSpan CacheSlidingTtl = TimeSpan.FromHours(6);

        public async Task<CepAddressResponse?> GetByCepAsync(string cep, CancellationToken cancellationToken = default)
        {
            var digits = new string((cep ?? string.Empty).Where(char.IsDigit).ToArray());
            if (digits.Length != 8)
            {
                throw new BadRequestException("CEP inválido. Informe 8 dígitos numéricos.");
            }

            var cacheKey = $"viacep:{digits}";
            if (memoryCache.TryGetValue(cacheKey, out CepAddressResponse? cached))
            {
                return cached;
            }

            ViaCepRawPayload? payload;
            try
            {
                payload = await httpClient.GetFromJsonAsync<ViaCepRawPayload>(
                    $"ws/{digits}/json/",
                    cancellationToken);
            }
            catch (HttpRequestException)
            {
                throw new BadRequestException("Não foi possível consultar o serviço de CEP no momento.");
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new BadRequestException("Tempo esgotado ao consultar o serviço de CEP.");
            }

            if (payload is null || payload.Erro)
            {
                return null;
            }

            var response = new CepAddressResponse
            {
                Cep = digits,
                Street = payload.Logradouro ?? string.Empty,
                Neighborhood = payload.Bairro ?? string.Empty,
                City = payload.Localidade ?? string.Empty,
                State = payload.Uf ?? string.Empty
            };

            memoryCache.Set(cacheKey, response, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = CacheAbsoluteTtl,
                SlidingExpiration = CacheSlidingTtl
            });

            return response;
        }
    }
}
