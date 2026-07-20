using Microsoft.AspNetCore.Mvc;
using OrderGenerator.Core.Models;
using OrderGenerator.Core.Services.Interfaces;

namespace OrderGenerator.Controllers
{
    /// <summary>
    /// Controlador REST da API para envio de ordens.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public sealed class OrdersController : ControllerBase
    {
        private readonly IFixInitiatorService _fixService;
        private readonly ILogger<OrdersController> _logger;

        public OrdersController(IFixInitiatorService fixService, ILogger<OrdersController> logger)
        {
            _fixService = fixService;
            _logger = logger;
        }

        /// <summary>
        /// Envia uma nova ordem para o mecanismo de liquidação via FIX 4.4.
        /// A requisição HTTP bloqueia até que um ExecutionReport seja recebido ou até ocorrer um timeout.
        /// </summary>
        /// <param name="request">O order request validado.</param>
        /// <param name="cancellationToken">Token de cancelamento da requisição HTTP.</param>
        [HttpPost]
        [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
        public async Task<IActionResult> SubmitOrder(
            [FromBody] OrderRequest request,
            CancellationToken cancellationToken)
        {
            // Validação adicional de negócio além das data annotations:
            // A propriedade Price deve ser múltiplo de 0.01.
            if (request.Price % 0.01m != 0m)
            {
                ModelState.AddModelError(nameof(request.Price), "O Price deve ser múltiplo de R$0.01.");
                return ValidationProblem();
            }

            if (!_fixService.IsSessionLoggedOn)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    new { error = "A sessão FIX não está conectada. Verifique se o OrderAccumulator está em execução." });
            }

            _logger.LogInformation("HTTP order received: {Symbol} {Side} {Qty}@{Price}",
                request.Symbol, request.Side, request.Quantity, request.Price);

            OrderResponse response = await _fixService.SendOrderAsync(request, cancellationToken);
            return Ok(response);
        }

        /// <summary>
        /// Health check — returns current FIX session status.
        /// </summary>
        [HttpGet("status")]
        public IActionResult GetStatus()
        {
            return Ok(new
            {
                fixSessionLoggedOn = _fixService.IsSessionLoggedOn,
                timestamp = DateTime.UtcNow
            });
        }
    }
}
