using System.ComponentModel.DataAnnotations;
using OrderGenerator.Core.Models;

namespace OrderAccumulator.Tests;

/// <summary>
/// Testes unitários para MultipleOfAttribute.
/// Verifica que a validação de múltiplo funciona para os casos do domínio (preço com 2 casas decimais).
/// </summary>
public sealed class MultipleOfAttributeTests
{
    // Instancia o atributo como a anotação faz: [MultipleOf(0.01)]
    private static MultipleOfAttribute Attribute => new(0.01);

    private ValidationResult? Validate(decimal? value)
    {
        var ctx = new ValidationContext(new object()) { MemberName = "Price" };
        return Attribute.GetValidationResult(value, ctx);
    }

    [Theory(DisplayName = "Valores que são múltiplos de 0.01 devem ser válidos")]
    [InlineData(0.01)]
    [InlineData(1.00)]
    [InlineData(10.50)]
    [InlineData(999.99)]
    public void Validate_MultipleOf001_ShouldPass(double value)
    {
        var result = Validate((decimal)value);
        Assert.Equal(ValidationResult.Success, result);
    }

    [Theory(DisplayName = "Valores com mais de 2 casas decimais devem ser inválidos")]
    [InlineData(0.001)]
    [InlineData(10.505)]
    [InlineData(99.999)]
    public void Validate_NotMultipleOf001_ShouldFail(double value)
    {
        var result = Validate((decimal)value);
        Assert.NotEqual(ValidationResult.Success, result);
        Assert.NotNull(result);
    }

    [Fact(DisplayName = "Valor null deve passar (responsabilidade do [Required])")]
    public void Validate_Null_ShouldPass()
    {
        var result = Validate(null);
        Assert.Equal(ValidationResult.Success, result);
    }

    [Fact(DisplayName = "Construtor com step <= 0 deve lançar ArgumentOutOfRangeException")]
    public void Constructor_NegativeStep_ShouldThrow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new MultipleOfAttribute(-0.01));
        Assert.Throws<ArgumentOutOfRangeException>(() => new MultipleOfAttribute(0));
    }
}
