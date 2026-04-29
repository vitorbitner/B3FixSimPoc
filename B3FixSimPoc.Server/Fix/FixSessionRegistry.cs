using QuickFix;

namespace B3FixSimPoc.Server.Fix;

public sealed class FixSessionRegistry
{
    private SessionID? _sessionId;
    private readonly object _gate = new();

    public void Set(SessionID sessionId)
    {
        lock (_gate)
        {
            _sessionId = sessionId;
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            _sessionId = null;
        }
    }

    public SessionID? Get()
    {
        lock (_gate)
        {
            return _sessionId;
        }
    }
}
