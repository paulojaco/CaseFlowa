using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OrderAccumulator.Apps;
using OrderAccumulator.Services;
using OrderAccumulator.Services.Interfaces;

// ============================================================
// OrderAccumulator — FIX 4.4 Acceptor (Order Clearing Engine)
// ============================================================
// Architecture:
//   IExposureService  — pure business logic, thread-safe, fully testable.
//   FixAcceptorApp    — thin FIX layer; delegates to IExposureService.
//   AcceptorHostedService — manages SocketAcceptor lifecycle.
// ============================================================

var host = Host.CreateDefaultBuilder(args)
    .ConfigureLogging(logging =>
    {
        logging.ClearProviders();
        logging.AddConsole();
        logging.SetMinimumLevel(LogLevel.Information);
    })
    .ConfigureServices(services =>
    {
        // Business logic — all financial validation lives here.
        services.AddSingleton<IExposureService, ExposureService>();

        // FIX application layer — thin adapter over QuickFix/n.
        services.AddSingleton<FixAcceptorApp>();

        // Hosted service that wraps the SocketAcceptor lifecycle.
        services.AddHostedService<AcceptorHostedService>();
    })
    .Build();

Console.WriteLine("=================================================");
Console.WriteLine("  OrderAccumulator — FIX 4.4 Acceptor");
Console.WriteLine("  Listening on port 5001");
Console.WriteLine("  Exposure Limit: R$ 100,000,000 per symbol");
Console.WriteLine("=================================================");

await host.RunAsync();
