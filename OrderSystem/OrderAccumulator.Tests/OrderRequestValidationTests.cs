using System.ComponentModel.DataAnnotations;
using OrderGenerator.Core.Models;

namespace OrderAccumulator.Tests;

/// <summary>
/// Testes de integração das anotações do OrderRequest.
/// Valida que o conjunto de DataAnnotations cobre todas as regras do enunciado.
/// </summary>
public sealed class OrderRequestValidationTests
{
    // Valida um OrderRequest usando o mesmo pipeline que o ASP.NET Core usaria.
    private static IList<ValidationResult> Validate(OrderRequest request)
    {
        var results = new List<ValidationResult>();
        var ctx = new ValidationContext(request);
        Validator.TryValidateObject(request, ctx, results, validateAllProperties: true);
        return results;
    }

    // ──────────────────────────────────────────────────────────────────────────
    // Request válido — linha base
    // ──────────────────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Request completamente válido não deve ter erros de validação")]
    public void Validate_ValidRequest_ShouldHaveNoErrors()
    {
        var request = new OrderRequest
        {
            Symbol   = "PETR4",
            Side     = "Buy",
            Quantity = 1_000,
            Price    = 50.25m
        };

        var errors = Validate(request);

        Assert.Empty(errors);
    }

    // ──────────────────────────────────────────────────────────────────────────
    // Símbolo
    // ──────────────────────────────────────────────────────────────────────────

    [Theory(DisplayName = "Símbolo inválido deve gerar erro de validação")]
    [InlineData("XPTO1")]
    [InlineData("petr4")]   // case-sensitive
    [InlineData("")]
    [InlineData("IBOV")]
    public void Validate_InvalidSymbol_ShouldFail(string symbol)
    {
        var request = new OrderRequest { Symbol = symbol, Side = "Buy", Quantity = 1, Price = 1m };
        var errors = Validate(request);
        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(OrderRequest.Symbol)));
    }

    [Theory(DisplayName = "Símbolos permitidos pelo enunciado devem ser válidos")]
    [InlineData("PETR4")]
    [InlineData("VALE3")]
    [InlineData("VIIA4")]
    public void Validate_AllowedSymbols_ShouldPass(string symbol)
    {
        var request = new OrderRequest { Symbol = symbol, Side = "Buy", Quantity = 1, Price = 1m };
        var errors = Validate(request);
        Assert.DoesNotContain(errors, e => e.MemberNames.Contains(nameof(OrderRequest.Symbol)));
    }

    // ──────────────────────────────────────────────────────────────────────────
    // Quantidade
    // ──────────────────────────────────────────────────────────────────────────

    [Theory(DisplayName = "Quantidade fora do intervalo [1, 99999] deve gerar erro")]
    [InlineData(0)]
    [InlineData(100_000)]
    [InlineData(-1)]
    public void Validate_InvalidQuantity_ShouldFail(int qty)
    {
        var request = new OrderRequest { Symbol = "PETR4", Side = "Buy", Quantity = qty, Price = 1m };
        var errors = Validate(request);
        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(OrderRequest.Quantity)));
    }

    // ──────────────────────────────────────────────────────────────────────────
    // Preço — range
    // ──────────────────────────────────────────────────────────────────────────

    [Theory(DisplayName = "Preço fora do intervalo [0.01, 999.99] deve gerar erro")]
    [InlineData(0)]
    [InlineData(1000)]
    public void Validate_PriceOutOfRange_ShouldFail(double price)
    {
        var request = new OrderRequest { Symbol = "PETR4", Side = "Buy", Quantity = 1, Price = (decimal)price };
        var errors = Validate(request);
        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(OrderRequest.Price)));
    }

    // ──────────────────────────────────────────────────────────────────────────
    // Preço — múltiplo de 0.01 (regra do [MultipleOfAttribute])
    // ──────────────────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Preço com 3 casas decimais deve gerar erro de validação")]
    public void Validate_PriceWithThreeDecimalPlaces_ShouldFail()
    {
        var request = new OrderRequest { Symbol = "PETR4", Side = "Buy", Quantity = 1, Price = 10.005m };
        var errors = Validate(request);
        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(OrderRequest.Price)));
    }

    [Fact(DisplayName = "Preço com exatamente 2 casas decimais deve passar")]
    public void Validate_PriceWithTwoDecimalPlaces_ShouldPass()
    {
        var request = new OrderRequest { Symbol = "PETR4", Side = "Buy", Quantity = 1, Price = 10.01m };
        var errors = Validate(request);
        Assert.DoesNotContain(errors, e => e.MemberNames.Contains(nameof(OrderRequest.Price)));
    }
}
