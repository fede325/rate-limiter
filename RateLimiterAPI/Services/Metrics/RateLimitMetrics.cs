using System.Collections.Concurrent;
using System.Diagnostics;

namespace RateLimiterAPI.Services.Metrics
{
    /// <summary>
    /// Implementation of rate limiting metrics collection
    /// </summary>
    public class RateLimitMetrics : IRateLimitMetrics
    {
        private readonly ILogger<RateLimitMetrics> _logger;
        private readonly object _metricsLock = new object();

        // Counters
        private long _totalRequests = 0;
        private long _allowedRequests = 0;
        private long _blockedRequests = 0;
        private long _totalClients = 0;
        private long _windowResets = 0;
        private long _cleanupOperations = 0;

        // Per-client tracking
        private readonly ConcurrentDictionary<string, ClientMetrics> _clientMetrics = new();

        // Endpoint tracking
        private readonly ConcurrentDictionary<string, EndpointMetrics> _endpointMetrics = new();

        // Performance metrics
        private readonly ConcurrentDictionary<string, PerformanceMetrics> _performanceMetrics = new();

        public RateLimitMetrics(ILogger<RateLimitMetrics> logger = null)
        {
            _logger = logger;
        }

        public void RecordRequestAllowed(string clientId, int currentCount, int remainingRequests)
        {
            Interlocked.Increment(ref _totalRequests);
            Interlocked.Increment(ref _allowedRequests);

            var clientMetric = _clientMetrics.GetOrAdd(clientId, _ => new ClientMetrics());
            clientMetric.AllowedRequests++;
            clientMetric.LastRequestTime = DateTime.UtcNow;

            _logger?.LogDebug("Metrics: Request allowed for client {ClientId}, Total: {Total}, Allowed: {Allowed}", 
                clientId, _totalRequests, _allowedRequests);
        }

        public void RecordRequestBlocked(string clientId, int currentCount, int limit)
        {
            Interlocked.Increment(ref _totalRequests);
            Interlocked.Increment(ref _blockedRequests);

            var clientMetric = _clientMetrics.GetOrAdd(clientId, _ => new ClientMetrics());
            clientMetric.BlockedRequests++;
            clientMetric.LastRequestTime = DateTime.UtcNow;

            _logger?.LogWarning("Metrics: Request blocked for client {ClientId}, Total: {Total}, Blocked: {Blocked}", 
                clientId, _totalRequests, _blockedRequests);
        }

        public void RecordClientRegistered(string clientId)
        {
            Interlocked.Increment(ref _totalClients);

            var clientMetric = _clientMetrics.GetOrAdd(clientId, _ => new ClientMetrics());
            clientMetric.FirstSeen = DateTime.UtcNow;

            _logger?.LogInformation("Metrics: New client registered {ClientId}, Total clients: {TotalClients}", 
                clientId, _totalClients);
        }

        public void RecordClientWindowReset(string clientId)
        {
            Interlocked.Increment(ref _windowResets);

            var clientMetric = _clientMetrics.GetOrAdd(clientId, _ => new ClientMetrics());
            clientMetric.WindowResets++;

            _logger?.LogDebug("Metrics: Window reset for client {ClientId}, Total resets: {TotalResets}", 
                clientId, _windowResets);
        }

        public void RecordCleanupOperation(int removedClients, int remainingClients)
        {
            Interlocked.Increment(ref _cleanupOperations);

            var cleanupMetric = _performanceMetrics.GetOrAdd("cleanup", _ => new PerformanceMetrics());
            cleanupMetric.TotalOperations++;
            cleanupMetric.LastOperationTime = DateTime.UtcNow;
            cleanupMetric.ItemsProcessed += removedClients;

            _logger?.LogInformation("Metrics: Cleanup completed, Removed: {Removed}, Remaining: {Remaining}, Total cleanups: {TotalCleanups}", 
                removedClients, remainingClients, _cleanupOperations);
        }

        public void UpdateStorageStatistics(int totalClients, int activeClients, long memoryUsage)
        {
            var storageMetric = _performanceMetrics.GetOrAdd("storage", _ => new PerformanceMetrics());
            storageMetric.CurrentValue = totalClients;
            storageMetric.ActiveValue = activeClients;
            storageMetric.MemoryUsage = memoryUsage;
            storageMetric.LastUpdate = DateTime.UtcNow;
        }

        public void RecordConfigurationValidation(bool isValid, string? errorMessage = null)
        {
            var configMetric = _performanceMetrics.GetOrAdd("configuration", _ => new PerformanceMetrics());
            configMetric.TotalOperations++;
            
            if (!isValid)
            {
                configMetric.ErrorCount++;
                _logger?.LogError("Metrics: Configuration validation failed: {ErrorMessage}", errorMessage);
            }
            else
            {
                _logger?.LogInformation("Metrics: Configuration validation successful");
            }
        }

        public void RecordEndpointUsage(string endpoint, string method, int statusCode, double durationMs)
        {
            var key = $"{method}:{endpoint}";
            var endpointMetric = _endpointMetrics.GetOrAdd(key, _ => new EndpointMetrics());
            
            endpointMetric.TotalRequests++;
            endpointMetric.TotalDurationMs += durationMs;
            endpointMetric.LastRequestTime = DateTime.UtcNow;
            
            // Update status code counts
            if (!endpointMetric.StatusCodes.ContainsKey(statusCode))
                endpointMetric.StatusCodes[statusCode] = 0;
            endpointMetric.StatusCodes[statusCode]++;

            // Update min/max duration
            if (durationMs < endpointMetric.MinDurationMs || endpointMetric.MinDurationMs == 0)
                endpointMetric.MinDurationMs = durationMs;
            if (durationMs > endpointMetric.MaxDurationMs)
                endpointMetric.MaxDurationMs = durationMs;
        }

        public MetricsSummary GetMetricsSummary()
        {
            lock (_metricsLock)
            {
                var now = DateTime.UtcNow;
                
                return new MetricsSummary
                {
                    Timestamp = now,
                    TotalRequests = _totalRequests,
                    AllowedRequests = _allowedRequests,
                    BlockedRequests = _blockedRequests,
                    TotalClients = _totalClients,
                    WindowResets = _windowResets,
                    CleanupOperations = _cleanupOperations,
                    AllowRate = _totalRequests > 0 ? (double)_allowedRequests / _totalRequests : 0,
                    BlockRate = _totalRequests > 0 ? (double)_blockedRequests / _totalRequests : 0,
                    TopClients = _clientMetrics.OrderByDescending(kvp => kvp.Value.TotalRequests)
                                           .Take(10)
                                           .Select(kvp => new ClientMetricSummary
                                           {
                                               ClientId = kvp.Key,
                                               TotalRequests = kvp.Value.TotalRequests,
                                               AllowedRequests = kvp.Value.AllowedRequests,
                                               BlockedRequests = kvp.Value.BlockedRequests,
                                               LastRequestTime = kvp.Value.LastRequestTime
                                           }).ToList(),
                    EndpointMetrics = _endpointMetrics.ToDictionary(
                        kvp => kvp.Key,
                        kvp => new EndpointMetricSummary
                        {
                            TotalRequests = kvp.Value.TotalRequests,
                            AverageDurationMs = kvp.Value.TotalRequests > 0 ? kvp.Value.TotalDurationMs / kvp.Value.TotalRequests : 0,
                            MinDurationMs = kvp.Value.MinDurationMs,
                            MaxDurationMs = kvp.Value.MaxDurationMs,
                            StatusCodes = kvp.Value.StatusCodes.ToDictionary()
                        }),
                    PerformanceMetrics = _performanceMetrics.ToDictionary(
                        kvp => kvp.Key,
                        kvp => new PerformanceMetricSummary
                        {
                            TotalOperations = kvp.Value.TotalOperations,
                            CurrentValue = kvp.Value.CurrentValue,
                            ActiveValue = kvp.Value.ActiveValue,
                            MemoryUsage = kvp.Value.MemoryUsage,
                            ItemsProcessed = kvp.Value.ItemsProcessed,
                            ErrorCount = kvp.Value.ErrorCount,
                            LastOperationTime = kvp.Value.LastOperationTime,
                            LastUpdate = kvp.Value.LastUpdate
                        })
                };
            }
        }
    }

    // Supporting classes for metrics storage
    internal class ClientMetrics
    {
        public DateTime FirstSeen { get; set; } = DateTime.UtcNow;
        public DateTime LastRequestTime { get; set; } = DateTime.UtcNow;
        public long AllowedRequests { get; set; }
        public long BlockedRequests { get; set; }
        public long WindowResets { get; set; }
        
        public long TotalRequests => AllowedRequests + BlockedRequests;
    }

    internal class EndpointMetrics
    {
        public long TotalRequests { get; set; }
        public double TotalDurationMs { get; set; }
        public double MinDurationMs { get; set; }
        public double MaxDurationMs { get; set; }
        public DateTime LastRequestTime { get; set; } = DateTime.UtcNow;
        public Dictionary<int, long> StatusCodes { get; set; } = new();
    }

    internal class PerformanceMetrics
    {
        public long TotalOperations { get; set; }
        public long CurrentValue { get; set; }
        public long ActiveValue { get; set; }
        public long MemoryUsage { get; set; }
        public long ItemsProcessed { get; set; }
        public long ErrorCount { get; set; }
        public DateTime LastOperationTime { get; set; }
        public DateTime LastUpdate { get; set; }
    }
}
