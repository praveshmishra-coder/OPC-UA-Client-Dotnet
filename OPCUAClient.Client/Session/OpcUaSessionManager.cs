using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Opc.Ua;
using Opc.Ua.Client;
using OPCUAClient.Infrastructure.Configuration;
using static Org.BouncyCastle.Math.EC.ECCurve;

namespace OPCUAClient.Client
{
    /// <summary>
    /// Manages OPC UA client session lifecycle.
    /// Handles connection, disconnection, and session health.
    /// </summary>
    public class OpcUaSessionManager : IDisposable
    {
        private readonly OpcUaConfiguration _config;
        private readonly ILogger<OpcUaSessionManager> _logger;
        private Session _session;
        private readonly SemaphoreSlim _connectionLock = new(1, 1);

        public OpcUaSessionManager(
            IOptions<OpcUaConfiguration> config,
            ILogger<OpcUaSessionManager> logger)
        {
            _config = config?.Value ?? throw new ArgumentNullException(nameof(config));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Gets the current session (may be null if not connected).
        /// </summary>
        public Session? CurrentSession => _session;

        /// <summary>
        /// Checks if currently connected.
        /// </summary>
        public bool IsConnected => _session != null && _session.Connected;

        /// <summary>
        /// Connects to the OPC UA server.
        /// </summary>
        public async Task<bool> ConnectAsync(CancellationToken cancellationToken = default)
        {
            await _connectionLock.WaitAsync(cancellationToken);
            try
            {
                // Already connected
                if (IsConnected)
                {
                    _logger.LogDebug("Already connected to OPC UA server");
                    return true;
                }

                // Clean up existing session if any
                if (_session != null)
                {
                    await DisconnectInternalAsync();
                }

                _logger.LogInformation("Connecting to OPC UA server: {Endpoint}", _config.Endpoint);

                // Create application configuration
                var appConfig = await CreateApplicationConfigurationAsync();

                // Discover endpoints
                var endpointUrl = _config.Endpoint;
                var endpointDescription = CoreClientUtils.SelectEndpoint(
                    endpointUrl,
                    useSecurity: false); // Use no security for simplicity

                // Create endpoint configuration
                var endpoint = CoreClientUtils.SelectEndpoint("opc.tcp://localhost:4840", false);
                var endpointConfig = EndpointConfiguration.Create(config);

                _session = await Session.Create(
                    config,
                    new ConfiguredEndpoint(null, endpoint, endpointConfig),
                    false,
                    "OPCUAClient",
                    60000,
                    null,
                    null
                );

                if (_session == null || !_session.Connected)
                {
                    _logger.LogError("Failed to create session");
                    return false;
                }

                _logger.LogInformation("Successfully connected to OPC UA server");
                _logger.LogInformation("Session Name: {SessionName}", _session.SessionName);
                _logger.LogInformation("Session Timeout: {Timeout}ms", _session.SessionTimeout);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error connecting to OPC UA server: {Endpoint}", _config.Endpoint);
                _session = null;
                return false;
            }
            finally
            {
                _connectionLock.Release();
            }
        }

        /// <summary>
        /// Disconnects from the OPC UA server.
        /// </summary>
        public async Task DisconnectAsync(CancellationToken cancellationToken = default)
        {
            await _connectionLock.WaitAsync(cancellationToken);
            try
            {
                await DisconnectInternalAsync();
            }
            finally
            {
                _connectionLock.Release();
            }
        }

        /// <summary>
        /// Internal disconnect method (assumes lock is already held).
        /// </summary>
        private async Task DisconnectInternalAsync()
        {
            if (_session != null)
            {
                _logger.LogInformation("Disconnecting from OPC UA server...");
                try
                {
                    await _session.CloseAsync();
                    _session.Dispose();
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error during disconnect");
                }
                finally
                {
                    _session = null;
                }
                _logger.LogInformation("Disconnected from OPC UA server");
            }
        }

        /// <summary>
        /// Creates the OPC UA application configuration.
        /// </summary>
        private async Task<ApplicationConfiguration> CreateApplicationConfigurationAsync()
        {
            var config = new ApplicationConfiguration
            {
                ApplicationName = "OPCUAClient",
                ApplicationType = ApplicationType.Client,
                ApplicationUri = "urn:localhost:OPCUAClient",
                ProductUri = "http://OPCUAClient.com",

                SecurityConfiguration = new SecurityConfiguration
                {
                    ApplicationCertificate = new CertificateIdentifier
                    {
                        StoreType = CertificateStoreType.Directory,
                        StorePath = Path.Combine(Directory.GetCurrentDirectory(), "pki", "own")
                    },
                    TrustedPeerCertificates = new CertificateTrustList
                    {
                        StoreType = CertificateStoreType.Directory,
                        StorePath = Path.Combine(Directory.GetCurrentDirectory(), "pki", "trusted")
                    },
                    RejectedCertificateStore = new CertificateTrustList
                    {
                        StoreType = CertificateStoreType.Directory,
                        StorePath = Path.Combine(Directory.GetCurrentDirectory(), "pki", "rejected")
                    },
                    AutoAcceptUntrustedCertificates = true,
                    AddAppCertToTrustedStore = true
                },

                TransportQuotas = new TransportQuotas
                {
                    OperationTimeout = 30000,
                    MaxStringLength = 1048576,
                    MaxByteStringLength = 4194304
                },

                ClientConfiguration = new ClientConfiguration
                {
                    DefaultSessionTimeout = 60000,
                    MinSubscriptionLifetime = 10000
                },

                DisableHiResClock = false
            };

            await config.ValidateAsync(ApplicationType.Client);
            return config;
        }

        public void Dispose()
        {
            _session?.Dispose();
            _connectionLock.Dispose();
            _logger.LogDebug("OpcUaSessionManager disposed");
        }
    }
}
