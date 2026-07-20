using OrderGenerator.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OrderGenerator.Core.Services.Interfaces
{
    public interface IFixInitiatorService
    {
        Task<OrderResponse> SendOrderAsync(OrderRequest request, CancellationToken cancellationToken = default);
        bool IsSessionLoggedOn { get; }
    }
}
