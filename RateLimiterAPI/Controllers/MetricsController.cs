using Microsoft.AspNetCore.Mvc;
using RateLimiterAPI.Services.Metrics;

namespace RateLimiterAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MetricsController : ControllerBase
    {
        private readonly IRateLimitMetrics _metrics;

        public MetricsController(IRateLimitMetrics metrics)
        {
            _metrics = metrics ?? throw new ArgumentNullException(nameof(metrics));
        }

        /// <summary>
        /// Gets comprehensive rate limiting metrics
        /// </summary>
        /// <remarks>
        /// Returns detailed metrics including request counts, client statistics,
        /// endpoint performance, and system health indicators.
        /// </remarks>
        /// <returns>Comprehensive metrics summary</returns>
        /// <response code="200">Metrics retrieved successfully</response>
        /// <response code="500">Internal server error</response>
        [HttpGet("summary")]
        public IActionResult GetMetricsSummary()
        {
            try
            {
                var summary = _metrics.GetMetricsSummary();
                return Ok(summary);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Error = "Internal server error", Message = ex.Message });
            }
        }

        /// <summary>
        /// Gets Prometheus-formatted metrics
        /// </summary>
        /// <remarks>
        /// Returns metrics in Prometheus format for scraping by monitoring systems.
        /// Includes counters, gauges, and histograms for rate limiting operations.
        /// </remarks>
        /// <returns>Prometheus-formatted metrics</returns>
        /// <response code="200">Prometheus metrics returned successfully</response>
        /// <response code="500">Internal server error</response>
        [HttpGet("prometheus")]
        public IActionResult GetPrometheusMetrics()
        {
            try
            {
                var summary = _metrics.GetMetricsSummary();
                var prometheusText = FormatPrometheusMetrics(summary);
                
                Response.ContentType = "text/plain; version=0.0.4";
                return Content(prometheusText);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Error = "Internal server error", Message = ex.Message });
            }
        }

        private string FormatPrometheusMetrics(MetricsSummary summary)
        {
            var lines = new List<string>();

            // Request metrics
            lines.Add("# HELP rate_limiter_requests_total Total number of rate limit requests");
            lines.Add("# TYPE rate_limiter_requests_total counter");
            lines.Add($"rate_limiter_requests_total {summary.TotalRequests}");

            lines.Add("# HELP rate_limiter_allowed_requests_total Total number of allowed requests");
            lines.Add("# TYPE rate_limiter_allowed_requests_total counter");
            lines.Add($"rate_limiter_allowed_requests_total {summary.AllowedRequests}");

            lines.Add("# HELP rate_limiter_blocked_requests_total Total number of blocked requests");
            lines.Add("# TYPE rate_limiter_blocked_requests_total counter");
            lines.Add($"rate_limiter_blocked_requests_total {summary.BlockedRequests}");

            // Client metrics
            lines.Add("# HELP rate_limiter_clients_total Total number of unique clients");
            lines.Add("# TYPE rate_limiter_clients_total gauge");
            lines.Add($"rate_limiter_clients_total {summary.TotalClients}");

            lines.Add("# HELP rate_limiter_window_resets_total Total number of window resets");
            lines.Add("# TYPE rate_limiter_window_resets_total counter");
            lines.Add($"rate_limiter_window_resets_total {summary.WindowResets}");

            // Storage metrics
            if (summary.PerformanceMetrics.TryGetValue("storage", out var storageMetrics))
            {
                lines.Add("# HELP rate_limiter_storage_clients Current number of clients in storage");
                lines.Add("# TYPE rate_limiter_storage_clients gauge");
                lines.Add($"rate_limiter_storage_clients {storageMetrics.CurrentValue}");

                lines.Add("# HELP rate_limiter_storage_active_clients Number of active clients");
                lines.Add("# TYPE rate_limiter_storage_active_clients gauge");
                lines.Add($"rate_limiter_storage_active_clients {storageMetrics.ActiveValue}");

                lines.Add("# HELP rate_limiter_storage_memory_bytes Estimated memory usage in bytes");
                lines.Add("# TYPE rate_limiter_storage_memory_bytes gauge");
                lines.Add($"rate_limiter_storage_memory_bytes {storageMetrics.MemoryUsage}");
            }

            // Cleanup metrics
            lines.Add("# HELP rate_limiter_cleanup_operations_total Total number of cleanup operations");
            lines.Add("# TYPE rate_limiter_cleanup_operations_total counter");
            lines.Add($"rate_limiter_cleanup_operations_total {summary.CleanupOperations}");

            // Rate metrics
            lines.Add("# HELP rate_limiter_allow_rate Rate of allowed requests (0-1)");
            lines.Add("# TYPE rate_limiter_allow_rate gauge");
            lines.Add($"rate_limiter_allow_rate {summary.AllowRate:F4}");

            lines.Add("# HELP rate_limiter_block_rate Rate of blocked requests (0-1)");
            lines.Add("# TYPE rate_limiter_block_rate gauge");
            lines.Add($"rate_limiter_block_rate {summary.BlockRate:F4}");

            // Top clients metrics
            lines.Add("# HELP rate_limiter_client_requests Total requests per client");
            lines.Add("# TYPE rate_limiter_client_requests gauge");
            foreach (var client in summary.TopClients.Take(5))
            {
                var sanitizedClientId = SanitizePrometheusLabel(client.ClientId);
                lines.Add($"rate_limiter_client_requests{{client=\"{sanitizedClientId}\"}} {client.TotalRequests}");
            }

            // Endpoint metrics
            lines.Add("# HELP rate_limiter_endpoint_requests_total Total requests per endpoint");
            lines.Add("# TYPE rate_limiter_endpoint_requests_total counter");
            foreach (var endpoint in summary.EndpointMetrics)
            {
                var sanitizedEndpoint = SanitizePrometheusLabel(endpoint.Key);
                lines.Add($"rate_limiter_endpoint_requests_total{{endpoint=\"{sanitizedEndpoint}\"}} {endpoint.Value.TotalRequests}");
            }

            lines.Add("# HELP rate_limiter_endpoint_duration_ms Average request duration per endpoint in milliseconds");
            lines.Add("# TYPE rate_limiter_endpoint_duration_ms gauge");
            foreach (var endpoint in summary.EndpointMetrics)
            {
                var sanitizedEndpoint = SanitizePrometheusLabel(endpoint.Key);
                lines.Add($"rate_limiter_endpoint_duration_ms{{endpoint=\"{sanitizedEndpoint}\"}} {endpoint.Value.AverageDurationMs:F2}");
            }

            // Configuration metrics
            if (summary.PerformanceMetrics.TryGetValue("configuration", out var configMetrics))
            {
                lines.Add("# HELP rate_limiter_configuration_validations_total Total configuration validations");
                lines.Add("# TYPE rate_limiter_configuration_validations_total counter");
                lines.Add($"rate_limiter_configuration_validations_total {configMetrics.TotalOperations}");

                lines.Add("# HELP rate_limiter_configuration_errors_total Total configuration validation errors");
                lines.Add("# TYPE rate_limiter_configuration_errors_total counter");
                lines.Add($"rate_limiter_configuration_errors_total {configMetrics.ErrorCount}");
            }

            // Add timestamp
            lines.Add($"# Generated at {summary.Timestamp:yyyy-MM-dd HH:mm:ss} UTC");

            return string.Join("\n", lines);
        }

        private string SanitizePrometheusLabel(string label)
        {
            // Sanitize label for Prometheus: replace non-alphanumeric with underscore
            return System.Text.RegularExpressions.Regex.Replace(label, "[^a-zA-Z0-9_]", "_");
        }
    }
}
