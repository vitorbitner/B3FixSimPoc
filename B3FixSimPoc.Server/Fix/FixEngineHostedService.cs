using QuickFix;
using QuickFix.Logger;
using QuickFix.Store;

namespace B3FixSimPoc.Server.Fix;

public sealed class FixEngineHostedService(
    IWebHostEnvironment env,
    ILogger<FixEngineHostedService> logger,
    B3FixApplication application) : IHostedService
{
    private ThreadedSocketAcceptor? _acceptor;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        var settingsPath = Path.Combine(env.ContentRootPath, "fixsettings.cfg");
        var settings = new SessionSettings(settingsPath);
        IMessageStoreFactory storeFactory = new FileStoreFactory(settings);
        ILogFactory logFactory = new FileLogFactory(settings);
        _acceptor = new ThreadedSocketAcceptor(application, storeFactory, settings, logFactory);
        _acceptor.Start();
        logger.LogInformation("QuickFIX/n acceptor started on settings: {Path}", settingsPath);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _acceptor?.Stop();
        logger.LogInformation("QuickFIX/n acceptor stopped.");
        return Task.CompletedTask;
    }
}
