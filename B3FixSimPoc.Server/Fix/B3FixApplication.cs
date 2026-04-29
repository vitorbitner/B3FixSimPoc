using QuickFix;
using QuickFix.Fields;
using NewOrderSingle = QuickFix.FIX44.NewOrderSingle;
using ExecutionReport = QuickFix.FIX44.ExecutionReport;

namespace B3FixSimPoc.Server.Fix;

public sealed class B3FixApplication(
    ILogger<B3FixApplication> logger,
    FixSessionRegistry registry) : MessageCracker, IApplication
{
    private long _execCounter = 100000;

    public void OnCreate(SessionID sessionID) => logger.LogInformation("FIX session created: {Session}", sessionID);

    public void OnLogon(SessionID sessionID)
    {
        registry.Set(sessionID);
        logger.LogInformation("FIX logon: {Session}", sessionID);
    }

    public void OnLogout(SessionID sessionID)
    {
        registry.Clear();
        logger.LogInformation("FIX logout: {Session}", sessionID);
    }

    public void ToAdmin(QuickFix.Message message, SessionID sessionID) { }
    public void FromAdmin(QuickFix.Message message, SessionID sessionID) { }
    public void ToApp(QuickFix.Message message, SessionID sessionId) => logger.LogInformation("ToApp: {MsgType}", message.Header.GetString(Tags.MsgType));
    public void FromApp(QuickFix.Message message, SessionID sessionID) => Crack(message, sessionID);

    public void OnMessage(NewOrderSingle msg, SessionID sessionID)
    {
        var clOrdId = msg.ClOrdID.Value;
        var symbol = msg.Symbol.Value;
        var side = msg.Side.Value;
        var qty = msg.OrderQty.Value;
        var price = msg.IsSetPrice() ? msg.Price.Value : 0m;
        var now = DateTime.UtcNow;
        var orderId = $"B3SIM-{Interlocked.Increment(ref _execCounter)}";

        var ack = new ExecutionReport(
            new OrderID(orderId),
            new ExecID($"ACK-{orderId}"),
            new ExecType(ExecType.NEW),
            new OrdStatus(OrdStatus.NEW),
            new Symbol(symbol),
            new Side(side),
            new LeavesQty(qty),
            new CumQty(0),
            new AvgPx(0))
        {
            ClOrdID = new ClOrdID(clOrdId),
            Symbol = new Symbol(symbol),
            OrderQty = new OrderQty(qty),
            LastQty = new LastQty(0),
            LastPx = new LastPx(0),
            TransactTime = new TransactTime(now)
        };
        if (price > 0)
        {
            ack.Price = new Price(price);
        }

        Session.SendToTarget(ack, sessionID);
        logger.LogInformation("Sent ACK ExecutionReport for ClOrdID={ClOrdId}", clOrdId);

        Thread.Sleep(400);

        var fill = new ExecutionReport(
            new OrderID(orderId),
            new ExecID($"FILL-{orderId}"),
            new ExecType(ExecType.FILL),
            new OrdStatus(OrdStatus.FILLED),
            new Symbol(symbol),
            new Side(side),
            new LeavesQty(0),
            new CumQty(qty),
            new AvgPx(price > 0 ? price : 100m))
        {
            ClOrdID = new ClOrdID(clOrdId),
            Symbol = new Symbol(symbol),
            OrderQty = new OrderQty(qty),
            LastQty = new LastQty(qty),
            LastPx = new LastPx(price > 0 ? price : 100m),
            TransactTime = new TransactTime(DateTime.UtcNow)
        };
        if (price > 0)
        {
            fill.Price = new Price(price);
        }

        Session.SendToTarget(fill, sessionID);
        logger.LogInformation("Sent FILLED ExecutionReport for ClOrdID={ClOrdId}", clOrdId);
    }

    public (bool Accepted, string OrderId, string Status, string Detail) SimulateInboundOrder(
        string clOrdId,
        string symbol,
        decimal quantity,
        decimal price,
        char side,
        char ordType,
        bool autoFill)
    {
        var sessionId = registry.Get();
        if (sessionId is null)
        {
            return (false, string.Empty, "REJECTED", "No active FIX session. Connect initiator first.");
        }

        var now = DateTime.UtcNow;
        var orderId = $"B3SIM-{Interlocked.Increment(ref _execCounter)}";
        var effectivePrice = price > 0 ? price : 100m;

        var ack = new ExecutionReport(
            new OrderID(orderId),
            new ExecID($"ACK-{orderId}"),
            new ExecType(ExecType.NEW),
            new OrdStatus(OrdStatus.NEW),
            new Symbol(symbol),
            new Side(side),
            new LeavesQty(quantity),
            new CumQty(0),
            new AvgPx(0))
        {
            ClOrdID = new ClOrdID(clOrdId),
            Symbol = new Symbol(symbol),
            OrderQty = new OrderQty(quantity),
            LastQty = new LastQty(0),
            LastPx = new LastPx(0),
            OrdType = new OrdType(ordType),
            TransactTime = new TransactTime(now)
        };
        if (price > 0)
        {
            ack.Price = new Price(price);
        }
        Session.SendToTarget(ack, sessionId);

        if (autoFill)
        {
            var fill = new ExecutionReport(
                new OrderID(orderId),
                new ExecID($"FILL-{orderId}"),
                new ExecType(ExecType.FILL),
                new OrdStatus(OrdStatus.FILLED),
                new Symbol(symbol),
                new Side(side),
                new LeavesQty(0),
                new CumQty(quantity),
                new AvgPx(effectivePrice))
            {
                ClOrdID = new ClOrdID(clOrdId),
                Symbol = new Symbol(symbol),
                OrderQty = new OrderQty(quantity),
                LastQty = new LastQty(quantity),
                LastPx = new LastPx(effectivePrice),
                OrdType = new OrdType(ordType),
                TransactTime = new TransactTime(DateTime.UtcNow)
            };
            if (price > 0)
            {
                fill.Price = new Price(price);
            }
            Session.SendToTarget(fill, sessionId);
        }

        return (true, orderId, autoFill ? "FILLED" : "NEW", "ACK sent and fill simulated.");
    }
}
