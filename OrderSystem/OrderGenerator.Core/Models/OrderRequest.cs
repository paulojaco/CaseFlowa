using System.ComponentModel.DataAnnotations;

namespace OrderGenerator.Core.Models
{
    public sealed record OrderRequest
    {
        [Required]
        [RegularExpression("^(PETR4|VALE3|VIIA4)$", ErrorMessage = "O Símbolo deve ser: PETR4, VALE3 ou VIIA4.")]
        public string Symbol { get; init; } = string.Empty;

        [Required]
        [RegularExpression("^(Buy|Sell)$", ErrorMessage = "O Side deve ser 'Buy' ou 'Sell'.")]
        public string Side { get; init; } = string.Empty;

        [Required]
        [Range(1, 99_999, ErrorMessage = "A Quantidade deve ser um inteiro positivo menor que 100.000.")]
        public int Quantity { get; init; }

        [Required]
        [Range(0.01, 999.99, ErrorMessage = "O Preço deve estar entre R$0.01 e R$999.99.")]
        [MultipleOf(0.01, ErrorMessage = "O Preço deve ser múltiplo de R$0.01 (no máximo 2 casas decimais).")]
        public decimal Price { get; init; }
    }
}
