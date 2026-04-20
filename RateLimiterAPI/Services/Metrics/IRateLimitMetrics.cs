namespace RateLimiterAPI.Services.Metrics
{
    /// <summary>
    /// Interface for collecting and managing rate limiting metrics
    /// </summary>
    public interface IRateLimitMetrics
    {
        /// <summary>
        /// Records a successful rate limit check
        /// </summary>
        void RecordRequestAllowed(string clientId, int currentCount, int remainingRequests);

        /// <summary>
        /// Records a rate limit violation
        /// </summary>
        void RecordRequestBlocked(string clientId, int currentCount, int limit);

        /// <summary>
        /// Records a new client registration
        /// </summary>
        void RecordClientRegistered(string clientId);

        /// <summary>
        /// Records a client window reset
        /// </summary>
        void RecordClientWindowReset(string clientId);

        /// <summary>
        /// Records storage cleanup operation
        /// </summary>
        void RecordCleanupOperation(int removedClients, int remainingClients);

        /// <summary>
        /// Updates storage statistics
        /// </summary>
        void UpdateStorageStatistics(int totalClients, int activeClients, long memoryUsage);

        /// <summary>
        /// Records configuration validation
        /// </summary>
        void RecordConfigurationValidation(bool isValid, string? errorMessage = null);

        /// <summary>
        /// Records API endpoint usage
        /// </summary>
        void RecordEndpointUsage(string endpoint, string method, int statusCode, double durationMs);

        /// <summary>
        /// Gets current metrics summary
        /// </summary>
        MetricsSummary GetMetricsSummary();
    }
}
