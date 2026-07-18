using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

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
        [Range(typeof(decimal), "0.01", "999.99", ErrorMessage = "O Preço deve estar entre R$0.01 e R$999.99.")]
        public decimal Price { get; init; }
    }
}
