using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OPCUAClient.Application.Interfaces
{
    // <summary>
    /// Abstraction for reading OPC UA node values.
    /// Follows Dependency Inversion Principle - Application layer defines the contract.
    /// </summary>
    public interface INodeReader
    {
        /// <summary>
        /// Connects to the OPC UA server.
        /// </summary>
        Task<bool> ConnectAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Disconnects from the OPC UA server.
        /// </summary>
        Task DisconnectAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Checks if currently connected to the OPC UA server.
        /// </summary>
        bool IsConnected { get; }

        /// <summary>
        /// Reads the value of a specific node.
        /// </summary>
        /// <param name="assetName">Asset name (e.g., "RoboticWelder_01")</param>
        /// <param name="signalName">Signal name (e.g., "Temperature")</param>
        /// <returns>Tuple of value and timestamp, or null if read failed</returns>
        Task<(object? Value, DateTime Timestamp)?> ReadNodeValueAsync(
            string assetName,
            string signalName,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Reads multiple node values in a single operation.
        /// </summary>
        /// <param name="assetName">Asset name</param>
        /// <param name="signalNames">List of signal names to read</param>
        /// <returns>Dictionary of signal names to their values and timestamps</returns>
        Task<Dictionary<string, (object? Value, DateTime Timestamp)>> ReadMultipleNodesAsync(
            string assetName,
            IEnumerable<string> signalNames,
            CancellationToken cancellationToken = default);
    }
}
