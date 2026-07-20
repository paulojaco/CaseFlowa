using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using QuickFix;
using QuickFix.Logger;
using QuickFix.Store;
using QuickFix.Transport;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OrderGenerator.Core.Services
{
    public sealed class InitiatorHostedService : IHostedService, IDisposable
    {
        private readonly FixInitiatorService _fixService;
        private readonly ILogger<InitiatorHostedService> _logger;
        private SocketInitiator? _initiator;

        public InitiatorHostedService(FixInitiatorService fixService, ILogger<InitiatorHostedService> logger)
        {
            _fixService = fixService;
            _logger = logger;
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Starting FIX Initiator...");

            try
            {
                var cfgPath = Path.Combine(AppContext.BaseDirectory, "initiator.cfg");
                var settings = new SessionSettings(cfgPath);
                var storeFactory = new FileStoreFactory(settings);
                var logFactory = new FileLogFactory(settings);

                _initiator = new SocketInitiator(_fixService, storeFactory, settings, logFactory, new QuickFix.FIX44.MessageFactory());
                _initiator.Start();

                _logger.LogInformation("FIX Initiator started. Connecting to localhost:5001.");
            }
            catch (Exception ex)
            {
                _logger.LogCritical(ex, "Falha ao iniciar o FIX Initiator.");
                throw;
            }

            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Stopping FIX Initiator...");
            _initiator?.Stop();
            return Task.CompletedTask;
        }

        public void Dispose()
        {
            _initiator?.Dispose();
        }
    }

}
