using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.Extensions.Logging;
using RateLimiterAPI.Services.Metrics;

namespace RateLimiterAPI.Services
{
    public interface IRateLimitService
    {
        RateLimitResult CheckLimit(string clientId);
        ClientStatistics GetStatistics(string clientId);
        StorageStatistics GetStorageStatistics();
        CleanupResult CleanupExpiredClients(int retentionMinutes);
    }

    public class RateLimitService : IRateLimitService
    {
        private readonly IRateLimitStorage _storage;
        private readonly RateLimitConfiguration _config;
        private readonly ILogger<RateLimitService> _logger;
        private readonly IRateLimitMetrics _metrics;

        public RateLimitService(IRateLimitStorage storage, RateLimitConfiguration config, IRateLimitMetrics metrics, ILogger<RateLimitService> logger = null)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _metrics = metrics ?? throw new ArgumentNullException(nameof(metrics));
            _logger = logger;
            _logger?.LogInformation("RateLimitService initialized with MaxRequests={MaxRequests}, WindowInSeconds={WindowInSeconds}", 
                _config.MaxRequests, _config.WindowInSeconds);
        }

        public RateLimitResult CheckLimit(string clientId)
        {
            if (string.IsNullOrWhiteSpace(clientId))
                throw new ArgumentException("Client ID cannot be null or empty", nameof(clientId));

            var stopwatch = Stopwatch.StartNew();
            
            _logger?.LogDebug("Checking rate limit for client: {ClientId}", clientId);

            var clientInfo = _storage.GetOrCreateClientInfo(clientId);
            
            // Record new client registration
            if (clientInfo.RequestCount == 0)
            {
                _metrics.RecordClientRegistered(clientId);
            }
            
            var wasReset = _storage.ResetClientIfWindowExpired(clientId, clientInfo, _config.WindowInSeconds);
            
            // Record window reset if it happened
            if (wasReset)
            {
                _metrics.RecordClientWindowReset(clientId);
            }
            
            // Check limit BEFORE incrementing
            var result = CreateRateLimitResult(clientInfo);
            
            // Only increment if allowed
            if (result.IsAllowed)
            {
                _storage.UpdateClientInfo(clientId, clientInfo);
                result.CurrentCount = clientInfo.RequestCount;
                result.RemainingRequests = Math.Max(0, _config.MaxRequests - clientInfo.RequestCount);
                
                // Record metrics for allowed request
                _metrics.RecordRequestAllowed(clientId, result.CurrentCount, result.RemainingRequests);
                
                _logger?.LogDebug("Request allowed for client: {ClientId}, Count: {Count}, Remaining: {Remaining}", 
                    clientId, result.CurrentCount, result.RemainingRequests);
            }
            else
            {
                // Record metrics for blocked request
                _metrics.RecordRequestBlocked(clientId, result.CurrentCount, _config.MaxRequests);
                
                _logger?.LogWarning("Rate limit exceeded for client: {ClientId}, Count: {Count}, Limit: {Limit}", 
                    clientId, result.CurrentCount, _config.MaxRequests);
            }

            stopwatch.Stop();
            return result;
        }

        public ClientStatistics GetStatistics(string clientId)
        {
            if (string.IsNullOrWhiteSpace(clientId))
                throw new ArgumentException("Client ID cannot be null or empty", nameof(clientId));

            var clientInfo = _storage.GetOrCreateClientInfo(clientId);

            return new ClientStatistics
            {
                ClientId = clientId,
                RequestCount = clientInfo.RequestCount,
                FirstRequestTime = clientInfo.RequestCount > 0 ? clientInfo.FirstRequestTime : null,
                LastRequestTime = clientInfo.RequestCount > 0 ? clientInfo.LastRequestTime : null,
                WindowStart = clientInfo.FirstRequestTime,
                WindowEnd = clientInfo.FirstRequestTime.AddSeconds(_config.WindowInSeconds)
            };
        }

        public StorageStatistics GetStorageStatistics()
        {
            _logger?.LogDebug("Retrieving storage statistics");
            var stats = _storage.GetStorageStatistics();
            
            // Update metrics with current storage statistics
            _metrics.UpdateStorageStatistics(stats.TotalClients, stats.ActiveClients, stats.MemoryUsageEstimate);
            
            _logger?.LogInformation("Storage stats: TotalClients={TotalClients}, ActiveClients={ActiveClients}, MemoryUsage={MemoryUsage} bytes", 
                stats.TotalClients, stats.ActiveClients, stats.MemoryUsageEstimate);
            return stats;
        }

        public CleanupResult CleanupExpiredClients(int retentionMinutes)
        {
            _logger?.LogInformation("Starting cleanup of expired clients with retention period: {RetentionMinutes} minutes", retentionMinutes);
            var result = _storage.CleanupExpiredClients(retentionMinutes);
            
            // Record cleanup operation metrics
            _metrics.RecordCleanupOperation(result.RemovedClients, result.RemainingClients);
            
            _logger?.LogInformation("Cleanup completed: Removed={Removed} clients, Remaining={Remaining} clients", 
                result.RemovedClients, result.RemainingClients);
            return result;
        }

        private RateLimitResult CreateRateLimitResult(ClientRequestInfo clientInfo)
        {
            var isAllowed = clientInfo.RequestCount <= _config.MaxRequests;
            var remainingRequests = Math.Max(0, _config.MaxRequests - clientInfo.RequestCount);
            var resetTime = clientInfo.FirstRequestTime.AddSeconds(_config.WindowInSeconds);

            return new RateLimitResult
            {
                IsAllowed = isAllowed,
                RemainingRequests = remainingRequests,
                ResetTime = resetTime,
                CurrentCount = clientInfo.RequestCount
            };
        }
    }

    public class ClientRequestInfo
    {
        public int RequestCount { get; set; }
        public DateTime FirstRequestTime { get; set; }
        public DateTime LastRequestTime { get; set; }
    }

    public class RateLimitResult
    {
        public bool IsAllowed { get; set; }
        public int RemainingRequests { get; set; }
        public DateTime ResetTime { get; set; }
        public int CurrentCount { get; set; }
    }

    public class ClientStatistics
    {
        public string ClientId { get; set; } = string.Empty;
        public int RequestCount { get; set; }
        public DateTime? FirstRequestTime { get; set; }
        public DateTime? LastRequestTime { get; set; }
        public DateTime WindowStart { get; set; }
        public DateTime WindowEnd { get; set; }
    }

    public class RateLimitConfiguration
    {
        public int MaxRequests { get; set; } = 10;
        public int WindowInSeconds { get; set; } = 60;
    }
}
