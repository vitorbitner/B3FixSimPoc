using QuickFix;
using QuickFix.Fields;
using QuickFix.Logger;
using QuickFix.Store;
using QuickFix.Transport;
using ExecutionReport = QuickFix.FIX44.ExecutionReport;
using NewOrderSingle = QuickFix.FIX44.NewOrderSingle;

var cfgPath = Path.Combine(AppContext.BaseDirectory, "fixclient.cfg");
if (!File.Exists(cfgPath))
{
    cfgPath = Path.Combine(Directory.GetCurrentDirectory(), "fixclient.cfg");
}

var app = new SampleFixClientApp();
var settings = new SessionSettings(cfgPath);
IMessageStoreFactory storeFactory = new FileStoreFactory(settings);
ILogFactory logFactory = new FileLogFactory(settings);
var initiator = new SocketInitiator(app, storeFactory, settings, logFactory);

initiator.Start();
Console.WriteLine("FIX client started. Waiting logon...");
await Task.Delay(2000);

if (app.ActiveSession is not null)
{
    var clOrdId = $"CL-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";
    var nos = new NewOrderSingle(
        new ClOrdID(clOrdId),
        new Symbol("PETR4"),
        new Side(Side.BUY),
        new TransactTime(DateTime.UtcNow),
        new OrdType(OrdType.LIMIT))
    {
        OrderQty = new OrderQty(100),
        Price = new Price(32.15m),
        TimeInForce = new TimeInForce(TimeInForce.DAY)
    };

    Session.SendToTarget(nos, app.ActiveSession);
    Console.WriteLine($"Sent NewOrderSingle ClOrdID={clOrdId}");
}
else
{
    Console.WriteLine("No active session. Check if simulator is running.");
}

Console.WriteLine("Waiting 5s for execution reports...");
await Task.Delay(5000);
initiator.Stop();

internal sealed class SampleFixClientApp : MessageCracker, IApplication
{
    public SessionID? ActiveSession { get; private set; }

    public void OnCreate(SessionID sessionID) => Console.WriteLine($"OnCreate {sessionID}");
    public void OnLogon(SessionID sessionID)
    {
        ActiveSession = sessionID;
        Console.WriteLine($"OnLogon {sessionID}");
    }

    public void OnLogout(SessionID sessionID)
    {
        ActiveSession = null;
        Console.WriteLine($"OnLogout {sessionID}");
    }

    public void ToAdmin(QuickFix.Message message, SessionID sessionID) { }
    public void FromAdmin(QuickFix.Message message, SessionID sessionID) { }
    public void ToApp(QuickFix.Message message, SessionID sessionId) { }
    public void FromApp(QuickFix.Message message, SessionID sessionID) => Crack(message, sessionID);

    public void OnMessage(ExecutionReport report, SessionID sessionId)
    {
        var ordStatus = report.OrdStatus.Value;
        var execType = report.ExecType.Value;
        Console.WriteLine(
            $"ExecutionReport ClOrdID={report.ClOrdID.Value} OrderID={report.OrderID.Value} ExecType={execType} OrdStatus={ordStatus} CumQty={report.CumQty.Value} LeavesQty={report.LeavesQty.Value}");
    }
}
