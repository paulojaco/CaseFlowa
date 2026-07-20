using Microsoft.Extensions.Logging.Abstractions;
using OrderAccumulator.Services;
using OrderAccumulator.Services.Interfaces;

namespace OrderAccumulator.Tests;

/// <summary>
/// Testes unitários para ExposureService — lógica de negócio central do OrderAccumulator.
/// Cobre aceitação, rejeição, limite absoluto e independência entre símbolos.
/// </summary>
public sealed class ExposureServiceTests
{
    // Fábrica que cria um serviço limpo (sem estado) para cada teste.
    private static ExposureService CreateService() =>
        new(NullLogger<ExposureService>.Instance);

    // ──────────────────────────────────────────────────────────────────────────
    // Grupo 1: Ordens de COMPRA
    // ──────────────────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Compra dentro do limite deve ser aceita e aumentar a exposição")]
    public void ProcessOrder_BuyWithinLimit_ShouldAcceptAndIncreaseExposure()
    {
        var svc = CreateService();

        ExposureResult result = svc.ProcessOrder("PETR4", isBuy: true, quantity: 1_000m, price: 50m);

        Assert.True(result.Accepted);
        Assert.Equal(50_000m, result.CurrentExposure);
    }

    [Fact(DisplayName = "Compra que ultrapassaria o limite deve ser rejeitada")]
    public void ProcessOrder_BuyExceedsLimit_ShouldReject()
    {
        var svc = CreateService();

        // Leva a exposição a exatamente R$ 100.000.000 (no limite — aceita).
        svc.ProcessOrder("PETR4", isBuy: true, quantity: 100_000m, price: 1_000m);

        // Qualquer compra adicional ultrapassa o limite → deve rejeitar.
        ExposureResult result = svc.ProcessOrder("PETR4", isBuy: true, quantity: 1m, price: 0.01m);

        Assert.False(result.Accepted);
        // A exposição não pode ter mudado após a rejeição.
        Assert.Equal(100_000_000m, result.CurrentExposure);
    }

    [Fact(DisplayName = "Ordem exatamente no limite (= R$100M) deve ser aceita")]
    public void ProcessOrder_BuyExactlyAtLimit_ShouldAccept()
    {
        var svc = CreateService();

        // 100.000 qty × R$1.000 = R$100.000.000 exatos.
        ExposureResult result = svc.ProcessOrder("PETR4", isBuy: true, quantity: 100_000m, price: 1_000m);

        Assert.True(result.Accepted);
        Assert.Equal(100_000_000m, result.CurrentExposure);
    }

    // ──────────────────────────────────────────────────────────────────────────
    // Grupo 2: Ordens de VENDA
    // ──────────────────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Venda dentro do limite deve ser aceita e diminuir a exposição")]
    public void ProcessOrder_SellWithinLimit_ShouldAcceptAndDecreaseExposure()
    {
        var svc = CreateService();

        ExposureResult result = svc.ProcessOrder("PETR4", isBuy: false, quantity: 1_000m, price: 50m);

        Assert.True(result.Accepted);
        Assert.Equal(-50_000m, result.CurrentExposure);
    }

    [Fact(DisplayName = "Venda que ultrapassaria o limite negativo deve ser rejeitada")]
    public void ProcessOrder_SellExceedsAbsoluteLimit_ShouldReject()
    {
        var svc = CreateService();

        // Venda que leva a exposição a exatamente -R$100.000.000 (no limite — aceita).
        svc.ProcessOrder("PETR4", isBuy: false, quantity: 100_000m, price: 1_000m);

        // Qualquer venda adicional empurraria abaixo de -R$100M → rejeitar.
        ExposureResult result = svc.ProcessOrder("PETR4", isBuy: false, quantity: 1m, price: 0.01m);

        Assert.False(result.Accepted);
        Assert.Equal(-100_000_000m, result.CurrentExposure);
    }

    // ──────────────────────────────────────────────────────────────────────────
    // Grupo 3: Ordens mistas (compra + venda se compensam)
    // ──────────────────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Compra seguida de venda equivalente deve resultar em exposição zero")]
    public void ProcessOrder_BuyThenEqualSell_ShouldResultInZeroExposure()
    {
        var svc = CreateService();

        svc.ProcessOrder("VALE3", isBuy: true,  quantity: 5_000m, price: 100m); // +500.000
        ExposureResult result = svc.ProcessOrder("VALE3", isBuy: false, quantity: 5_000m, price: 100m); // -500.000

        Assert.True(result.Accepted);
        Assert.Equal(0m, result.CurrentExposure);
    }

    [Fact(DisplayName = "Compra de R$90M e venda de R$80M deve resultar em exposição de R$10M")]
    public void ProcessOrder_MixedOrders_ShouldAccumulateNetExposure()
    {
        var svc = CreateService();

        svc.ProcessOrder("VIIA4", isBuy: true,  quantity: 90_000m, price: 1_000m); // +90M
        ExposureResult result = svc.ProcessOrder("VIIA4", isBuy: false, quantity: 80_000m, price: 1_000m); // -80M

        Assert.True(result.Accepted);
        Assert.Equal(10_000_000m, result.CurrentExposure);
    }

    // ──────────────────────────────────────────────────────────────────────────
    // Grupo 4: Isolamento entre símbolos
    // ──────────────────────────────────────────────────────────────────────────

    [Fact(DisplayName = "Exposição de um símbolo não afeta outro símbolo")]
    public void ProcessOrder_DifferentSymbols_ShouldHaveIndependentExposures()
    {
        var svc = CreateService();

        // PETR4 no limite máximo.
        svc.ProcessOrder("PETR4", isBuy: true, quantity: 100_000m, price: 1_000m);

        // VALE3 deve começar do zero — independente do PETR4.
        ExposureResult vale3Result = svc.ProcessOrder("VALE3", isBuy: true, quantity: 1m, price: 1m);

        Assert.True(vale3Result.Accepted);
        Assert.Equal(1m, vale3Result.CurrentExposure);
    }

    [Fact(DisplayName = "GetExposures deve retornar snapshot de todos os símbolos processados")]
    public void GetExposures_AfterMultipleSymbols_ShouldReturnAllSnapshots()
    {
        var svc = CreateService();

        svc.ProcessOrder("PETR4", isBuy: true, quantity: 1_000m, price: 10m);  // +10.000
        svc.ProcessOrder("VALE3", isBuy: false, quantity: 500m,  price: 20m);  // -10.000

        IReadOnlyDictionary<string, decimal> exposures = svc.GetExposures();

        Assert.Equal(2, exposures.Count);
        Assert.Equal(10_000m,  exposures["PETR4"]);
        Assert.Equal(-10_000m, exposures["VALE3"]);
    }
}
