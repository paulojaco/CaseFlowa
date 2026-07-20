using OrderGenerator.Core.Models;

namespace OrderGenerator.Core.Services.Interfaces
{
    public interface IFixInitiatorService
    {
        Task<OrderResponse> SendOrderAsync(OrderRequest request, CancellationToken cancellationToken = default);
        bool IsSessionLoggedOn { get; }
    }
}
