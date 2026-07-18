namespace OrderGenerator.Core.Models
{
    public sealed record OrderResponse
    {
        public string ClOrdID { get; init; } = string.Empty;
        public string Status { get; init; } = string.Empty;
        public string Message { get; init; } = string.Empty;
        public decimal? Price { get; init; }
        public int? Quantity { get; init; }
        public string? Symbol { get; init; }
        public string? Side { get; init; }
        public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    }
}
