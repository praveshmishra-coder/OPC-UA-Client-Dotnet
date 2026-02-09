using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OPCUAClient.Application.Services;
using OPCUAClient.Infrastructure.Configuration;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OPCUAClient.Services
{
    public class AssetPollingHostedService : BackgroundService
    {
        private readonly AssetPollingService _pollingService;
        private readonly OpcUaConfiguration _config;
        private readonly ILogger<AssetPollingHostedService> _logger;
        private readonly IHostApplicationLifetime _applicationLifetime;

        public AssetPollingHostedService(
            AssetPollingService pollingService,
            IOptions<OpcUaConfiguration> config,
            ILogger<AssetPollingHostedService> logger,
            IHostApplicationLifetime applicationLifetime)
        {
            _pollingService = pollingService;
            _config = config.Value;
            _logger = logger;
            _applicationLifetime = applicationLifetime;
        }

        public override async Task StartAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("===================================");
            _logger.LogInformation("OPC UA Clean Client Starting");
            _logger.LogInformation("===================================");
            _logger.LogInformation("Server Endpoint: {Endpoint}", _config.Endpoint);

            var subscriptionAssets = _pollingService.GetSubscriptionAssets().ToList();
            var pollingAssets = _pollingService.GetPollingAssets().ToList();

            _logger.LogInformation("Subscription Assets: {Count}", subscriptionAssets.Count);
            foreach (var asset in subscriptionAssets)
            {
                _logger.LogInformation("  📡 {AssetName} [{SignalCount} signals]",
                    asset.Name, asset.Signals.Count);
            }

            _logger.LogInformation("Polling Assets: {Count}", pollingAssets.Count);
            foreach (var asset in pollingAssets)
            {
                _logger.LogInformation("  🔄 {AssetName} [{SignalCount} signals]",
                    asset.Name, asset.Signals.Count);
            }

            _logger.LogInformation("Polling Interval: {Interval}ms", _config.PollingIntervalMs);
            _logger.LogInformation("Subscription Publishing Interval: {Interval}ms",
                _config.SubscriptionPublishingIntervalMs);
            _logger.LogInformation("===================================");

            await base.StartAsync(cancellationToken);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                _logger.LogInformation("Asset monitoring service started");

                // Connect to server
                var connected = await _pollingService.EnsureConnectedAsync(stoppingToken);
                if (!connected)
                {
                    _logger.LogWarning("Initial connection failed - will retry");
                }

                // Initialize subscriptions for subscription-mode assets
                await _pollingService.InitializeSubscriptionsAsync(
                    _config.SubscriptionPublishingIntervalMs);

                // Main monitoring loop
                while (!stoppingToken.IsCancellationRequested)
                {
                    try
                    {
                        // Poll only polling-mode assets
                        await _pollingService.PollPollingModeAssetsAsync(stoppingToken);

                        // Display all asset values
                        DisplayAssetValues();

                        // Wait for next polling interval
                        await Task.Delay(_config.PollingIntervalMs, stoppingToken);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error during monitoring cycle");
                        await Task.Delay(Math.Min(_config.PollingIntervalMs, 5000), stoppingToken);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogCritical(ex, "Fatal error in asset monitoring service");
                _applicationLifetime.StopApplication();
            }
        }

        private void DisplayAssetValues()
        {
            var allAssets = _pollingService.GetAllAssets().ToList();

            Console.WriteLine();
            Console.WriteLine("===========================================");
            Console.WriteLine($"  Monitoring Time: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            Console.WriteLine("===========================================");

            foreach (var asset in allAssets)
            {
                Console.WriteLine();

                // Show mode indicator
                string modeIcon = asset.Mode == "Subscription" ? "📡" : "🔄";
                string modeLabel = asset.Mode == "Subscription" ? "Subscription" : "Polling";

                Console.WriteLine($"{modeIcon} [{asset.Name}] - {modeLabel} Mode");
                Console.WriteLine("-------------------------------------------");

                foreach (var signal in asset.Signals)
                {
                    var status = signal.HasValue ? "✓" : "✗";
                    var value = signal.GetFormattedValue();
                    var timestamp = signal.HasValue
                        ? signal.LastUpdated.ToString("HH:mm:ss.fff")
                        : "N/A";

                    Console.WriteLine($"  {status} {signal.Name,-15}: {value,-15} @ {timestamp}");
                }

                Console.WriteLine("-------------------------------------------");
            }

            Console.WriteLine();
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Asset monitoring service stopping...");
            await _pollingService.DisconnectAsync(cancellationToken);
            _logger.LogInformation("===================================");
            _logger.LogInformation("OPC UA Clean Client Stopped");
            _logger.LogInformation("===================================");
            await base.StopAsync(cancellationToken);
        }
    }
}