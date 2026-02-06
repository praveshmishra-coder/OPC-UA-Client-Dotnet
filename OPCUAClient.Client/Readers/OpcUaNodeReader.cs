using Opc.Ua;
using Opc.Ua.Client;
using Opc.Ua.Configuration;
using Microsoft.Extensions.Logging;
using OPCUAClient.Application.Interfaces;

namespace OPCUAClient.Client
{
    /// <summary>
    /// Implementation of INodeReader using OPC UA .NET Standard SDK.
    /// Handles reading node values from the OPC UA server.
    /// </summary>
    public class OpcUaNodeReader : INodeReader
    {
        private readonly OpcUaSessionManager _sessionManager;
        private readonly ILogger<OpcUaNodeReader> _logger;

        public OpcUaNodeReader(
            OpcUaSessionManager sessionManager,
            ILogger<OpcUaNodeReader> logger)
        {
            _sessionManager = sessionManager ?? throw new ArgumentNullException(nameof(sessionManager));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <inheritdoc/>
        public bool IsConnected => _sessionManager.IsConnected;

        /// <inheritdoc/>
        public async Task<bool> ConnectAsync(CancellationToken cancellationToken = default)
        {
            return await _sessionManager.ConnectAsync(cancellationToken);
        }

        /// <inheritdoc/>
        public async Task DisconnectAsync(CancellationToken cancellationToken = default)
        {
            await _sessionManager.DisconnectAsync(cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<(object? Value, DateTime Timestamp)?> ReadNodeValueAsync(
            string assetName,
            string signalName,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var session = _sessionManager.CurrentSession;
                if (session == null || !session.Connected)
                {
                    _logger.LogWarning("Cannot read node - not connected to OPC UA server");
                    return null;
                }

                // Build NodeId
                var nodeId = NodeIdBuilder.BuildSignalNodeId(assetName, signalName);

                // Read the node value
                var nodeToRead = new ReadValueId
                {
                    NodeId = nodeId,
                    AttributeId = Attributes.Value
                };

                var nodesToRead = new ReadValueIdCollection { nodeToRead };

                // Perform the read operation
                session.Read(
                    requestHeader: null,
                    maxAge: 0,
                    timestampsToReturn: TimestampsToReturn.Both,
                    nodesToRead: nodesToRead,
                    out DataValueCollection results,
                    out DiagnosticInfoCollection diagnosticInfos);

                // Check for errors
                if (results == null || results.Count == 0)
                {
                    _logger.LogWarning("No results returned for {AssetName}.{SignalName}", assetName, signalName);
                    return null;
                }

                var result = results[0];

                // Check status code
                if (StatusCode.IsBad(result.StatusCode))
                {
                    _logger.LogWarning("Bad status code reading {AssetName}.{SignalName}: {StatusCode}",
                        assetName, signalName, result.StatusCode);
                    return null;
                }

                var value = result.Value;
                var timestamp = result.SourceTimestamp != DateTime.MinValue
                    ? result.SourceTimestamp
                    : DateTime.UtcNow;

                _logger.LogTrace("Read {AssetName}.{SignalName} = {Value} @ {Timestamp}",
                    assetName, signalName, value, timestamp);

                return (value, timestamp);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reading node {AssetName}.{SignalName}", assetName, signalName);
                return null;
            }
        }

        /// <inheritdoc/>
        public async Task<Dictionary<string, (object? Value, DateTime Timestamp)>> ReadMultipleNodesAsync(
            string assetName,
            IEnumerable<string> signalNames,
            CancellationToken cancellationToken = default)
        {
            var results = new Dictionary<string, (object? Value, DateTime Timestamp)>();

            try
            {
                var session = _sessionManager.CurrentSession;
                if (session == null || !session.Connected)
                {
                    _logger.LogWarning("Cannot read nodes - not connected to OPC UA server");
                    return results;
                }

                var signalList = signalNames.ToList();
                if (!signalList.Any())
                {
                    _logger.LogWarning("No signal names provided for reading");
                    return results;
                }

                _logger.LogDebug("Reading {Count} nodes for asset {AssetName}", signalList.Count, assetName);

                // Build NodeIds for all signals
                var nodesToRead = new ReadValueIdCollection();
                foreach (var signalName in signalList)
                {
                    var nodeId = NodeIdBuilder.BuildSignalNodeId(assetName, signalName);
                    nodesToRead.Add(new ReadValueId
                    {
                        NodeId = nodeId,
                        AttributeId = Attributes.Value
                    });
                }

                // Perform batch read operation
                session.Read(
                    requestHeader: null,
                    maxAge: 0,
                    timestampsToReturn: TimestampsToReturn.Both,
                    nodesToRead: nodesToRead,
                    out DataValueCollection readResults,
                    out DiagnosticInfoCollection diagnosticInfos);

                // Process results
                if (readResults == null || readResults.Count == 0)
                {
                    _logger.LogWarning("No results returned for asset {AssetName}", assetName);
                    return results;
                }

                for (int i = 0; i < signalList.Count && i < readResults.Count; i++)
                {
                    var signalName = signalList[i];
                    var result = readResults[i];

                    if (StatusCode.IsBad(result.StatusCode))
                    {
                        _logger.LogWarning("Bad status code reading {AssetName}.{SignalName}: {StatusCode}",
                            assetName, signalName, result.StatusCode);
                        continue;
                    }

                    var value = result.Value;
                    var timestamp = result.SourceTimestamp != DateTime.MinValue
                        ? result.SourceTimestamp
                        : DateTime.UtcNow;

                    results[signalName] = (value, timestamp);

                    _logger.LogTrace("Read {AssetName}.{SignalName} = {Value} @ {Timestamp}",
                        assetName, signalName, value, timestamp);
                }

                _logger.LogDebug("Successfully read {SuccessCount}/{TotalCount} nodes for asset {AssetName}",
                    results.Count, signalList.Count, assetName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reading multiple nodes for asset {AssetName}", assetName);
            }

            return results;
        }
    }
}
