using Microsoft.Extensions.Logging;
using OrderAccumulator.Services.Interfaces;
using System.Collections.Concurrent;

namespace OrderAccumulator.Services
{
    public sealed class ExposureService : IExposureService
    {
        private const decimal ExposureLimit = 100_000_000m;

        private readonly ConcurrentDictionary<string, decimal> _exposures = new(StringComparer.OrdinalIgnoreCase);

        private readonly ConcurrentDictionary<string, object> _symbolLocks = new(StringComparer.OrdinalIgnoreCase);

        private readonly ILogger<ExposureService> _logger;

        public ExposureService(ILogger<ExposureService> logger)
        {
            _logger = logger;
        }

        public ExposureResult ProcessOrder(string symbol, bool isBuy, decimal quantity, decimal price)
        {
            // Guarantee a stable lock object per symbol. Concurrent callers for the SAME symbol
            // will wait here; callers for DIFFERENT symbols proceed in parallel.
            var symbolLock = _symbolLocks.GetOrAdd(symbol, _ => new object());

            lock (symbolLock)
            {
                // Financial calculation: NEVER use float/double.
                decimal orderValue = price * quantity;
                decimal currentExposure = _exposures.GetOrAdd(symbol, 0m);
                decimal delta = isBuy ? orderValue : -orderValue;
                decimal newExposure = currentExposure + delta;

                _logger.LogInformation(
                    "Order evaluation: Symbol={Symbol} Side={Side} Qty={Qty} Price={Price:C} " +
                    "OrderValue={Value:C} CurrentExposure={Current:C} ProjectedExposure={Projected:C}",
                    symbol, isBuy ? "BUY" : "SELL", quantity, price, orderValue, currentExposure, newExposure);

                // Absolute limit check: |projected exposure| must not exceed the limit.
                if (Math.Abs(newExposure) > ExposureLimit)
                {
                    _logger.LogWarning(
                        "Order REJECTED: Symbol={Symbol} — Projected absolute exposure {Projected:C} exceeds limit {Limit:C}",
                        symbol, Math.Abs(newExposure), ExposureLimit);

                    return new ExposureResult(
                        Accepted: false,
                        Message: $"Exposure limit exceeded. Projected: {Math.Abs(newExposure):C}, Limit: {ExposureLimit:C}",
                        CurrentExposure: currentExposure);
                }

                // Atomically commit the new exposure. The lock guarantees no other thread
                // has modified this symbol's exposure between the read and this write.
                _exposures[symbol] = newExposure;

                _logger.LogInformation(
                    "Order ACCEPTED: Symbol={Symbol} — New exposure committed: {NewExposure:C}",
                    symbol, newExposure);

                return new ExposureResult(
                    Accepted: true,
                    Message: $"Order accepted. New exposure for {symbol}: {newExposure:C}",
                    CurrentExposure: newExposure);
            }
        }


        public IReadOnlyDictionary<string, decimal> GetExposures()
        {
            // Return a snapshot copy — safe to enumerate outside of lock.
            return new Dictionary<string, decimal>(_exposures, StringComparer.OrdinalIgnoreCase);
        }
    }
}
