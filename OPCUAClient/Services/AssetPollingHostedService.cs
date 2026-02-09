using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OPCUAClient.Application.Services;
using OPCUAClient.Domain.Entities;
using OPCUAClient.Infrastructure.Configuration;

namespace OPCUAClient.Services
{
    /// <summary>
    /// Background hosted service that polls OPC UA nodes at regular intervals.
    /// Integrates with .NET Generic Host for proper startup/shutdown.
    /// </summary>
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
            _pollingService = pollingService ?? throw new ArgumentNullException(nameof(pollingService));
            _config = config?.Value ?? throw new ArgumentNullException(nameof(config));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _applicationLifetime = applicationLifetime ?? throw new ArgumentNullException(nameof(applicationLifetime));
        }

        /// <summary>
        /// Called when the hosted service starts.
        /// </summary>
        public override async Task StartAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("===================================");
            _logger.LogInformation("OPC UA Clean Client Starting");
            _logger.LogInformation("===================================");
            _logger.LogInformation("Server Endpoint: {Endpoint}", _config.Endpoint);
            _logger.LogInformation("Polling Interval: {Interval}ms", _config.PollingIntervalMs);
            _logger.LogInformation("===================================");

            await base.StartAsync(cancellationToken);
        }

        /// <summary>
        /// Main execution loop - polls assets at configured interval.
        /// </summary>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                _logger.LogInformation("Asset polling service started");
                Console.WriteLine("HOSTED SERVICE STARTED");


                // Initial connection attempt
                var connected = await _pollingService.EnsureConnectedAsync(stoppingToken);
                if (!connected)
                {
                    _logger.LogWarning("Initial connection failed - will retry on next poll cycle");
                }

                // Main polling loop
                while (!stoppingToken.IsCancellationRequested)
                {
                    try
                    {
                        // Poll all assets
                        await _pollingService.PollAllAssetsAsync(stoppingToken);

                        // Display current values
                        DisplayAssetValues();

                        // Wait for next polling interval
                        await Task.Delay(_config.PollingIntervalMs, stoppingToken);
                    }
                    catch (OperationCanceledException)
                    {
                        // Normal shutdown
                        break;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error during polling cycle");

                        // Wait before retrying
                        await Task.Delay(Math.Min(_config.PollingIntervalMs, 5000), stoppingToken);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogCritical(ex, "Fatal error in asset polling service");
                _applicationLifetime.StopApplication();
            }
        }

        /// <summary>
        /// Displays current asset values to console.
        /// </summary>
        private void DisplayAssetValues()
        {
            var assets = _pollingService.GetAllAssets();

            System.Console.WriteLine();
            System.Console.WriteLine("===========================================");
            System.Console.WriteLine($"  Polling Time: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            System.Console.WriteLine("===========================================");

            foreach (var asset in assets)
            {
                System.Console.WriteLine();
                System.Console.WriteLine($"[{asset.Name}]");
                System.Console.WriteLine("-------------------------------------------");

                foreach (var signal in asset.Signals)
                {
                    var status = signal.HasValue ? "✓" : "✗";
                    var value = signal.GetFormattedValue();
                    var timestamp = signal.HasValue
                        ? signal.LastUpdated.ToString("HH:mm:ss")
                        : "N/A";

                    System.Console.WriteLine($"  {status} {signal.Name,-15}: {value,-15} @ {timestamp}");
                }

                System.Console.WriteLine("-------------------------------------------");
            }

            System.Console.WriteLine();
        }

        /// <summary>
        /// Called when the hosted service stops.
        /// </summary>
        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Asset polling service stopping...");

            // Disconnect from OPC UA server
            await _pollingService.DisconnectAsync(cancellationToken);

            _logger.LogInformation("===================================");
            _logger.LogInformation("OPC UA Clean Client Stopped");
            _logger.LogInformation("===================================");

            await base.StopAsync(cancellationToken);
        }
    }
}
