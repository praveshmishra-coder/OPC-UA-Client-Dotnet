using OPCUAClient.Application.Interfaces;
using Microsoft.Extensions.Logging;
using OPCUAClient.Domain.Entities;
using Microsoft.Extensions.Configuration;


namespace OPCUAClient.Application.Services
{
    public class AssetPollingService
    {
        private readonly INodeReader _nodeReader;
        private readonly ILogger<AssetPollingService> _logger;
        private readonly Dictionary<string, Asset> _assets = new();

        public AssetPollingService(
            INodeReader nodeReader,
            ILogger<AssetPollingService> logger)
        {
            _nodeReader = nodeReader ?? throw new ArgumentNullException(nameof(nodeReader));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Registers an asset to be monitored.
        /// </summary>
        public void RegisterAsset(Asset asset)
        {
            if (asset == null)
                throw new ArgumentNullException(nameof(asset));

            _assets[asset.Name] = asset;
            _logger.LogInformation("Registered asset: {AssetName} with {SignalCount} signals",
                asset.Name, asset.Signals.Count);
        }

        /// <summary>
        /// Ensures connection to OPC UA server.
        /// </summary>
        public async Task<bool> EnsureConnectedAsync(CancellationToken cancellationToken = default)
        {
            if (_nodeReader.IsConnected)
                return true;

            _logger.LogInformation("Attempting to connect to OPC UA server...");
            var connected = await _nodeReader.ConnectAsync(cancellationToken);

            if (connected)
            {
                _logger.LogInformation("Successfully connected to OPC UA server");
            }
            else
            {
                _logger.LogWarning("Failed to connect to OPC UA server");
            }

            return connected;
        }

        /// <summary>
        /// Polls all registered assets and updates their signal values.
        /// </summary>
        public async Task PollAllAssetsAsync(CancellationToken cancellationToken = default)
        {
            if (!_assets.Any())
            {
                _logger.LogWarning("No assets registered for polling");
                return;
            }

            // Ensure connection before polling
            if (!await EnsureConnectedAsync(cancellationToken))
            {
                _logger.LogError("Cannot poll assets - not connected to OPC UA server");
                return;
            }

            foreach (var asset in _assets.Values)
            {
                await PollAssetAsync(asset, cancellationToken);
            }
        }

        /// <summary>
        /// Polls a single asset and updates all its signal values.
        /// </summary>
        private async Task PollAssetAsync(Asset asset, CancellationToken cancellationToken)
        {
            try
            {
                _logger.LogDebug("Polling asset: {AssetName}", asset.Name);

                // Get list of signal names to read
                var signalNames = asset.Signals.Select(s => s.Name).ToList();

                // Read all signals in one batch operation
                var results = await _nodeReader.ReadMultipleNodesAsync(
                    asset.Name,
                    signalNames,
                    cancellationToken);

                // Update asset with new values
                foreach (var (signalName, (value, timestamp)) in results)
                {
                    try
                    {
                        asset.UpdateSignalValue(signalName, value, timestamp);
                        _logger.LogTrace("Updated {AssetName}.{SignalName} = {Value}",
                            asset.Name, signalName, value);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to update signal value: {AssetName}.{SignalName}",
                            asset.Name, signalName);
                    }
                }

                _logger.LogDebug("Successfully polled asset: {AssetName} ({SignalCount} signals)",
                    asset.Name, results.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error polling asset: {AssetName}", asset.Name);
            }
        }

        /// <summary>
        /// Gets all registered assets.
        /// </summary>
        public IEnumerable<Asset> GetAllAssets()
        {
            return _assets.Values;
        }

        /// <summary>
        /// Gets a specific asset by name.
        /// </summary>
        public Asset? GetAsset(string assetName)
        {
            _assets.TryGetValue(assetName, out var asset);
            return asset;
        }

        /// <summary>
        /// Disconnects from the OPC UA server.
        /// </summary>
        public async Task DisconnectAsync(CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Disconnecting from OPC UA server...");
            await _nodeReader.DisconnectAsync(cancellationToken);
            _logger.LogInformation("Disconnected from OPC UA server");
        }
    }
}
