namespace RateLimiterAPI.Services.Metrics
{
    /// <summary>
    /// Summary of all rate limiting metrics
    /// </summary>
    public class MetricsSummary
    {
        public DateTime Timestamp { get; set; }
        public long TotalRequests { get; set; }
        public long AllowedRequests { get; set; }
        public long BlockedRequests { get; set; }
        public long TotalClients { get; set; }
        public long WindowResets { get; set; }
        public long CleanupOperations { get; set; }
        public double AllowRate { get; set; }
        public double BlockRate { get; set; }
        public List<ClientMetricSummary> TopClients { get; set; } = new();
        public Dictionary<string, EndpointMetricSummary> EndpointMetrics { get; set; } = new();
        public Dictionary<string, PerformanceMetricSummary> PerformanceMetrics { get; set; } = new();
    }

    /// <summary>
    /// Summary metrics for a specific client
    /// </summary>
    public class ClientMetricSummary
    {
        public string ClientId { get; set; } = string.Empty;
        public long TotalRequests { get; set; }
        public long AllowedRequests { get; set; }
        public long BlockedRequests { get; set; }
        public DateTime LastRequestTime { get; set; }
    }

    /// <summary>
    /// Summary metrics for an API endpoint
    /// </summary>
    public class EndpointMetricSummary
    {
        public long TotalRequests { get; set; }
        public double AverageDurationMs { get; set; }
        public double MinDurationMs { get; set; }
        public double MaxDurationMs { get; set; }
        public Dictionary<int, long> StatusCodes { get; set; } = new();
    }

    /// <summary>
    /// Summary metrics for performance operations
    /// </summary>
    public class PerformanceMetricSummary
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
