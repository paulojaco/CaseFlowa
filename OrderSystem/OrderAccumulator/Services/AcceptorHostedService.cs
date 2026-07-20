using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OrderAccumulator.Apps;
using QuickFix;
using QuickFix.Logger;
using QuickFix.Store;

namespace OrderAccumulator.Services
{
    public sealed class AcceptorHostedService : IHostedService, IDisposable
    {
        private readonly FixAcceptorApp _fixApp;
        private readonly ILogger<AcceptorHostedService> _logger;
        private ThreadedSocketAcceptor? _acceptor;

        public AcceptorHostedService(FixAcceptorApp fixApp, ILogger<AcceptorHostedService> logger)
        {
            _fixApp = fixApp;
            _logger = logger;
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Starting FIX Acceptor...");

            try
            {
                var cfgPath = Path.Combine(AppContext.BaseDirectory, "acceptor.cfg");
                var settings = new SessionSettings(cfgPath);
                var storeFactory = new FileStoreFactory(settings);
                var logFactory = new FileLogFactory(settings);

                _acceptor = new ThreadedSocketAcceptor(_fixApp, storeFactory, settings, logFactory, new QuickFix.FIX44.MessageFactory());
                _acceptor.Start();

                _logger.LogInformation("FIX Acceptor started. Listening on port 5001.");
            }
            catch (Exception ex)
            {
                _logger.LogCritical(ex, "Failed to start FIX Acceptor.");
                throw;
            }

            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Stopping FIX Acceptor...");
            _acceptor?.Stop();
            return Task.CompletedTask;
        }

        public void Dispose()
        {
            _acceptor?.Dispose();
        }
    }
}
