using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OPCUAClient.Infrastructure.Configuration
{
    /// <summary>
    /// Configuration model for OPC UA client settings from appsettings.json.
    /// </summary>
    public class OpcUaConfiguration
    {
        public const string SectionName = "OpcUa";

        /// <summary>
        /// OPC UA server endpoint URL.
        /// </summary>
        public string Endpoint { get; set; } = "opc.tcp://localhost:4840";

        /// <summary>
        /// Polling interval in milliseconds.
        /// </summary>
        public int PollingIntervalMs { get; set; } = 2000;
    }

    /// <summary>
    /// Configuration model for asset definitions from appsettings.json.
    /// </summary>
    public class AssetsConfiguration
    {
        public const string SectionName = "Assets";

        /// <summary>
        /// Dictionary of asset names to their signal lists.
        /// Key: Asset name (e.g., "RoboticWelder_01")
        /// Value: List of signal names to monitor
        /// </summary>
        public Dictionary<string, List<string>> Assets { get; set; } = new();
    }
}
