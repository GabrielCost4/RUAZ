namespace RUAZ.Domain.Entities
{
    public class ShippingAddress
    {
        public string ZipCode { get; private set; } = string.Empty;
        public string Street { get; private set; } = string.Empty;
        public string Number { get; private set; } = string.Empty;
        public string Complement { get; private set; } = string.Empty;
        public string Neighborhood { get; private set; } = string.Empty;
        public string City { get; private set; } = string.Empty;
        public string State { get; private set; } = string.Empty;

        private ShippingAddress()
        {
        }

        public ShippingAddress(
            string zipCode,
            string street,
            string number,
            string? complement,
            string neighborhood,
            string city,
            string state)
        {
            var digits = new string((zipCode ?? string.Empty).Where(char.IsDigit).ToArray());
            if (digits.Length != 8)
            {
                throw new ArgumentException("CEP inválido. Informe 8 dígitos.", nameof(zipCode));
            }

            if (string.IsNullOrWhiteSpace(street))
            {
                throw new ArgumentException("O logradouro é obrigatório.", nameof(street));
            }

            if (string.IsNullOrWhiteSpace(number))
            {
                throw new ArgumentException("O número do endereço é obrigatório.", nameof(number));
            }

            if (string.IsNullOrWhiteSpace(city))
            {
                throw new ArgumentException("A cidade é obrigatória.", nameof(city));
            }

            var normalizedState = (state ?? string.Empty).Trim().ToUpperInvariant();
            if (normalizedState.Length != 2)
            {
                throw new ArgumentException("A UF deve ter 2 letras.", nameof(state));
            }

            ZipCode = digits;
            Street = street.Trim();
            Number = number.Trim();
            Complement = complement?.Trim() ?? string.Empty;
            Neighborhood = neighborhood?.Trim() ?? string.Empty;
            City = city.Trim();
            State = normalizedState;
        }
    }
}
