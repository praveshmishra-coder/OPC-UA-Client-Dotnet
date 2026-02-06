using Opc.Ua;
using Opc.Ua.Client;
using Opc.Ua.Configuration;

namespace OPCUAClient.Client
{
    // <summary>
    /// Utility class for building OPC UA NodeIds from asset and signal names.
    /// Matches the server's node structure: Assets/AssetName/SignalName
    /// </summary>
    public static class NodeIdBuilder
    {
        private const ushort NamespaceIndex = 1; // Custom namespace index (not the standard OPC UA namespace)

        /// <summary>
        /// Builds a NodeId for a specific signal on an asset.
        /// </summary>
        /// <param name="assetName">Asset name (e.g., "RoboticWelder_01")</param>
        /// <param name="signalName">Signal name (e.g., "Temperature")</param>
        /// <returns>NodeId for the signal</returns>
        public static NodeId BuildSignalNodeId(string assetName, string signalName)
        {
            if (string.IsNullOrWhiteSpace(assetName))
                throw new ArgumentException("Asset name cannot be null or empty", nameof(assetName));

            if (string.IsNullOrWhiteSpace(signalName))
                throw new ArgumentException("Signal name cannot be null or empty", nameof(signalName));

            // Build NodeId matching server structure: AssetName.SignalName
            var identifier = $"{assetName}.{signalName}";
            return new NodeId(identifier, NamespaceIndex);
        }

        /// <summary>
        /// Builds NodeIds for multiple signals on the same asset.
        /// </summary>
        public static List<NodeId> BuildSignalNodeIds(string assetName, IEnumerable<string> signalNames)
        {
            return signalNames.Select(signalName => BuildSignalNodeId(assetName, signalName)).ToList();
        }
    }
}
