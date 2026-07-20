namespace OrderAccumulator.Services.Interfaces
{
    public sealed record ExposureResult(bool Accepted, string Message, decimal CurrentExposure);

    public interface IExposureService
    {
        ExposureResult ProcessOrder(string symbol, bool isBuy, decimal quantity, decimal price);

        IReadOnlyDictionary<string, decimal> GetExposures();
    }
}
