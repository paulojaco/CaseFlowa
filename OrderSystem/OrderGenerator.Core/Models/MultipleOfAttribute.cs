using System.ComponentModel.DataAnnotations;

namespace OrderGenerator.Core.Models
{
    /// <summary>
    /// Valida que um valor decimal é múltiplo do passo informado.
    /// Exemplo: [MultipleOf(0.01)] garante no máximo 2 casas decimais.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter,
        AllowMultiple = false)]
    public sealed class MultipleOfAttribute : ValidationAttribute
    {
        private readonly decimal _step;

        /// <param name="step">O divisor exato que o valor deve respeitar (ex.: 0.01).</param>
        public MultipleOfAttribute(double step)
        {
            if (step <= 0)
                throw new ArgumentOutOfRangeException(nameof(step), "O passo deve ser um valor positivo.");

            _step = (decimal)step;
        }

        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value is null)
                return ValidationResult.Success; // [Required] cuida do null separadamente.

            if (value is not decimal decimalValue)
                return new ValidationResult($"O campo {validationContext.DisplayName} deve ser do tipo decimal.");

            // Usa módulo com decimal para evitar erros de ponto flutuante.
            if (decimalValue % _step != 0m)
            {
                string errorMessage = ErrorMessage
                    ?? $"O campo {validationContext.DisplayName} deve ser múltiplo de {_step}.";

                return new ValidationResult(errorMessage, [validationContext.MemberName!]);
            }

            return ValidationResult.Success;
        }
    }
}
