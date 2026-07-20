using Microsoft.Extensions.Logging;
using OrderGenerator.Core.Models;
using OrderGenerator.Core.Services.Interfaces;
using QuickFix;
using QuickFix.Fields;
using QuickFix.FIX44;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Net.Mime.MediaTypeNames;
using Message = QuickFix.Message;

namespace OrderGenerator.Core.Services
{
    public sealed class FixInitiatorService : MessageCracker, IApplication, IFixInitiatorService
    {
        private readonly ConcurrentDictionary<string, TaskCompletionSource<ExecutionReport>> _pendingOrders
            = new(StringComparer.Ordinal);

        private readonly ILogger<FixInitiatorService> _logger;
        private SessionID? _sessionId;

        private const int OrderTimeoutSeconds = 15;

        public bool IsSessionLoggedOn => _sessionId is not null
            && Session.LookupSession(_sessionId)?.IsLoggedOn == true;

        public FixInitiatorService(ILogger<FixInitiatorService> logger)
        {
            _logger = logger;
        }

        #region Métodos de Aplicação FIX

        public void OnCreate(SessionID sessionID)
        {
            _logger.LogInformation("Sessão FIX criada: {SessionID}", sessionID);
        }

        public void OnLogon(SessionID sessionID)
        {
            _sessionId = sessionID;
            _logger.LogInformation("Logon FIX realizado com sucesso: {SessionID}", sessionID);
        }

        public void OnLogout(SessionID sessionID)
        {
            _sessionId = null;
            _logger.LogWarning("Logout FIX efetuado: {SessionID}", sessionID);

            // Cancela todas as Orders pendentes — a sessão não está mais disponível.
            foreach (var kv in _pendingOrders)
            {
                kv.Value.TrySetException(new InvalidOperationException("Sessão FIX desconectada."));
            }
            _pendingOrders.Clear();
        }

        public void ToAdmin(Message message, SessionID sessionID) { }
        public void FromAdmin(Message message, SessionID sessionID) { }
        public void ToApp(Message message, SessionID sessionID) { }

        public void FromApp(Message message, SessionID sessionID)
        {
            // MessageCracker encaminha para a sobrecarga correta OnMessage.
            Crack(message, sessionID);
        }

        #endregion

        public async Task<OrderResponse> SendOrderAsync(OrderRequest request, CancellationToken cancellationToken = default)
        {
            if (!IsSessionLoggedOn)
            {
                return new OrderResponse
                {
                    Status = "Error",
                    Message = "A sessão FIX não está logada. Verifique se o OrderAccumulator está em execução.",
                    Timestamp = DateTime.UtcNow
                };
            }

            string clOrdId = Guid.NewGuid().ToString("N")[..20];

            var tcs = new TaskCompletionSource<ExecutionReport>(TaskCreationOptions.RunContinuationsAsynchronously);
            _pendingOrders[clOrdId] = tcs;

            try
            {
                QuickFix.FIX44.NewOrderSingle order = BuildNewOrderSingle(clOrdId, request);
                Session.SendToTarget(order, _sessionId!);
                _logger.LogInformation("NewOrderSingle enviado: ClOrdID={ClOrdID} Symbol={Symbol} Side={Side}",
                    clOrdId, request.Symbol, request.Side);

                // Await the TCS or timeout, whichever comes first.
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(TimeSpan.FromSeconds(OrderTimeoutSeconds));

                try
                {
                    ExecutionReport report = await tcs.Task.WaitAsync(cts.Token);
                    return BuildResponse(clOrdId, request, report);
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    _logger.LogWarning("Order timeout: ClOrdID={ClOrdID}", clOrdId);
                    return new OrderResponse
                    {
                        ClOrdID = clOrdId,
                        Status = "Timeout",
                        Message = $"Nenhuma resposta do Accumulator em {OrderTimeoutSeconds}s.",
                        Symbol = request.Symbol,
                        Side = request.Side,
                        Quantity = request.Quantity,
                        Price = request.Price,
                        Timestamp = DateTime.UtcNow
                    };
                }
            }
            finally
            {
                _pendingOrders.TryRemove(clOrdId, out _);
            }
        }

        private static QuickFix.FIX44.NewOrderSingle BuildNewOrderSingle(string clOrdId, OrderRequest request)
        {
            char fixSide = request.Side == "Buy" ? Side.BUY : Side.SELL;

            return new QuickFix.FIX44.NewOrderSingle(
                new ClOrdID(clOrdId),
                new Symbol(request.Symbol),
                new Side(fixSide),
                new TransactTime(DateTime.UtcNow),
                new OrdType(OrdType.LIMIT))
            {
                OrderQty = new OrderQty(request.Quantity),
                Price = new Price(request.Price),
                TimeInForce = new TimeInForce(TimeInForce.DAY),
            };
        }

        // NEW: handler para ExecutionReport — completa a TaskCompletionSource pendente
        public void OnMessage(ExecutionReport report, SessionID sessionID)
        {
            try
            {
                string clOrdId = report.IsSetField(ClOrdID.TAG) ? report.ClOrdID.Value : string.Empty;

                if (string.IsNullOrEmpty(clOrdId))
                {
                    _logger.LogWarning("ExecutionReport recebido sem ClOrdID. ExecType={ExecType}",
                        report.IsSetField(ExecType.TAG) ? report.ExecType.Value : '?');
                    return;
                }

                if (_pendingOrders.TryGetValue(clOrdId, out var tcs))
                {
                    _logger.LogInformation("ExecutionReport recebido: ClOrdID={ClOrdID} ExecType={ExecType}",
                        clOrdId, report.IsSetField(ExecType.TAG) ? report.ExecType.Value : '?');

                    tcs.TrySetResult(report);
                }
                else
                {
                    _logger.LogInformation("ExecutionReport para ClOrdID desconhecido: {ClOrdID}", clOrdId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao processar ExecutionReport.");
            }
        }

        private static OrderResponse BuildResponse(string clOrdId, OrderRequest request, ExecutionReport report)
        {
            char execType = report.ExecType.Value;
            bool accepted = execType == ExecType.NEW;

            string text = report.IsSetField(58) ? report.Text.Value : string.Empty;

            return new OrderResponse
            {
                ClOrdID = clOrdId,
                Status = accepted ? "Accepted" : "Rejected",
                Message = accepted
                    ? $"Pedido para {request.Symbol} aceito."
                    : $"Pedido rejeitado: {text}",
                Symbol = request.Symbol,
                Side = request.Side,
                Quantity = request.Quantity,
                Price = request.Price,
                Timestamp = DateTime.UtcNow
            };
        }
    }
}
