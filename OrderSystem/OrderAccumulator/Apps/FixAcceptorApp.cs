using Microsoft.Extensions.Logging;
using OrderAccumulator.Services.Interfaces;
using QuickFix;
using QuickFix.Fields;
using QuickFix.FIX44;
using Message = QuickFix.Message;
using Text = QuickFix.Fields.Text;

namespace OrderAccumulator.Apps
{
    public sealed class FixAcceptorApp : MessageCracker, IApplication
    {
        private readonly IExposureService _exposureService;
        private readonly ILogger<FixAcceptorApp> _logger;

        public FixAcceptorApp(IExposureService exposureService, ILogger<FixAcceptorApp> logger)
        {
            _exposureService = exposureService;
            _logger = logger;
        }

        #region Métodos de Aplicação FIX

        public void OnCreate(SessionID sessionID)
        {
            _logger.LogInformation("Sessão FIX criada: {SessionID}", sessionID);
        }

        public void OnLogon(SessionID sessionID)
        {
            _logger.LogInformation("FIX Logon: {SessionID}", sessionID);
        }

        public void OnLogout(SessionID sessionID)
        {
            _logger.LogInformation("FIX Logout: {SessionID}", sessionID);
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

        public void OnMessage(NewOrderSingle order, SessionID sessionID)
        {
            // Extract fields from the incoming FIX message.
            string clOrdId = order.ClOrdID.Value;
            string symbol = order.Symbol.Value;
            char side = order.Side.Value;
            // CRITICAL: Parse as decimal (not double/float) for financial precision.
            decimal quantity = (decimal)order.OrderQty.Value;
            decimal price = (decimal)order.Price.Value;

            bool isBuy = side == Side.BUY;

            _logger.LogInformation(
                "Received NewOrderSingle: ClOrdID={ClOrdID} Symbol={Symbol} Side={Side} Qty={Qty} Price={Price}",
                clOrdId, symbol, side == Side.BUY ? "BUY" : "SELL", quantity, price);

            ExposureResult result = _exposureService.ProcessOrder(symbol, isBuy, quantity, price);

            ExecutionReport report = result.Accepted
                ? BuildAcceptedReport(clOrdId, symbol, side, quantity, price)
                : BuildRejectedReport(clOrdId, symbol, side, quantity, price, result.Message);

            Session.SendToTarget(report, sessionID);

            _logger.LogInformation(
                "Sent ExecutionReport: ClOrdID={ClOrdID} Status={Status}",
                clOrdId, result.Accepted ? "ACCEPTED" : "REJECTED");
        }

        private static ExecutionReport BuildAcceptedReport(
        string clOrdId, string symbol, char side, decimal qty, decimal price)
        {
            // FIX 4.4: ExecType=New(0), OrdStatus=New(0) — order accepted by the market.
            return new ExecutionReport(
                new OrderID(Guid.NewGuid().ToString("N")[..12]),
                new ExecID(Guid.NewGuid().ToString("N")[..12]),
                new ExecType(ExecType.NEW),
                new OrdStatus(OrdStatus.NEW),
                new Symbol(symbol),
                new Side(side),
                new LeavesQty(qty),
                new CumQty(0m),
                new AvgPx(price))
            {
                ClOrdID = new ClOrdID(clOrdId),
                OrderQty = new OrderQty(qty),
                Price = new Price(price),
            };
        }

        private static ExecutionReport BuildRejectedReport(
            string clOrdId, string symbol, char side, decimal qty, decimal price, string reason)
        {
            // FIX 4.4: ExecType=Rejected(8), OrdStatus=Rejected(8) — order denied.
            return new ExecutionReport(
                new OrderID("NONE"),
                new ExecID(Guid.NewGuid().ToString("N")[..12]),
                new ExecType(ExecType.REJECTED),
                new OrdStatus(OrdStatus.REJECTED),
                new Symbol(symbol),
                new Side(side),
                new LeavesQty(0m),
                new CumQty(0m),
                new AvgPx(0m))
            {
                ClOrdID = new ClOrdID(clOrdId),
                OrderQty = new OrderQty(qty),
                Price = new Price(price),
                OrdRejReason = new OrdRejReason(OrdRejReason.OTHER),
                Text = new Text(reason[..Math.Min(reason.Length, 58)]) // FIX Text field max length
            };
        }
    }
}
