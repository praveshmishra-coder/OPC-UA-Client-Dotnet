using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OPCUAClient.Application.Interfaces;
using OPCUAClient.Application.Services;
using OPCUAClient.Infrastructure.Configuration;
using OPCUAClient.Infrastructure.Loaders;
using OPCUAClient.Client;
using OPCUAClient.Services;

namespace OPCUAClient;

/// <summary>
/// Entry point for the OPC UA Clean Client application.
/// Configures dependency injection and starts the hosted service.
/// </summary>
class Program
{
    static async Task Main(string[] args)
    {
        // Create and configure the host builder
        var host = Host.CreateDefaultBuilder(args)
            .ConfigureAppConfiguration((context, config) =>
            {
                // Load configuration from appsettings.json
                config.SetBasePath(Directory.GetCurrentDirectory());
                config.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
                config.AddEnvironmentVariables();
            })
            .ConfigureServices((context, services) =>
            {
                // Register configuration options
                services.Configure<OpcUaConfiguration>(
                    context.Configuration.GetSection(OpcUaConfiguration.SectionName));

                // Infrastructure Layer - Configuration Loader
                services.AddSingleton<AssetConfigurationLoader>();

                // OPC UA Client Layer - Session and Node Reader
                services.AddSingleton<OpcUaSessionManager>();
                services.AddSingleton<INodeReader, OpcUaNodeReader>();

                // Application Layer - Polling Service

                // Register assets from configuration
                services.AddSingleton<AssetPollingService>(serviceProvider =>
                {
                    var loader = serviceProvider.GetRequiredService<AssetConfigurationLoader>();
                    var nodeReader = serviceProvider.GetRequiredService<INodeReader>();
                    var logger = serviceProvider
                        .GetRequiredService<ILogger<AssetPollingService>>();

                    var pollingService = new AssetPollingService(nodeReader, logger);

                    var assets = loader.LoadAssets();
                    foreach (var asset in assets)
                    {
                        pollingService.RegisterAsset(asset);
                    }

                    return pollingService;
                });


                // Hosted Service - Background Polling
                services.AddHostedService<AssetPollingHostedService>();
            })
            .ConfigureLogging((context, logging) =>
            {
                // Configure logging
                logging.ClearProviders();
                logging.AddConsole();
                logging.AddDebug();

                // Apply logging configuration from appsettings.json
                logging.AddConfiguration(context.Configuration.GetSection("Logging"));
            })
            .UseConsoleLifetime() // Enable Ctrl+C shutdown
            .Build();
        Console.WriteLine("PROGRAM STARTED");


        // Run the host (starts all hosted services)
        await host.RunAsync();
    }
}
