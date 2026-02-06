using Microsoft.Extensions.Logging;
using OPCUAClient.Domain.Entities;
using Microsoft.Extensions.Configuration;




namespace OPCUAClient.Infrastructure.Loaders
{
    // <summary>
    /// Loads asset configurations from appsettings.json.
    /// Infrastructure concern - depends on Microsoft.Extensions.Configuration.
    /// </summary>
    public class AssetConfigurationLoader
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<AssetConfigurationLoader> _logger;

        public AssetConfigurationLoader(
            IConfiguration configuration,
            ILogger<AssetConfigurationLoader> logger)
        {
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Loads all assets from configuration.
        /// </summary>
        public IEnumerable<Asset> LoadAssets()
        {
            _logger.LogInformation("Loading asset configurations from appsettings.json");

            var assetsSection = _configuration.GetSection("Assets");

            if (!assetsSection.Exists())
            {
                _logger.LogWarning("No Assets section found in configuration");
                return Enumerable.Empty<Asset>();
            }

            var assets = new List<Asset>();

            foreach (var assetSection in assetsSection.GetChildren())
            {
                var assetName = assetSection.Key;
                var signalNames = assetSection.Get<List<string>>();

                if (signalNames == null || !signalNames.Any())
                {
                    _logger.LogWarning("Asset {AssetName} has no signals defined", assetName);
                    continue;
                }

                var asset = new Asset(assetName);

                foreach (var signalName in signalNames)
                {
                    var signal = new Signal(signalName);
                    asset.AddSignal(signal);
                    _logger.LogDebug("Added signal: {AssetName}.{SignalName}", assetName, signalName);
                }

                assets.Add(asset);
                _logger.LogInformation("Loaded asset: {AssetName} with {SignalCount} signals",
                    assetName, signalNames.Count);
            }

            _logger.LogInformation("Loaded {AssetCount} assets from configuration", assets.Count);

            return assets;
        }
    }
}
