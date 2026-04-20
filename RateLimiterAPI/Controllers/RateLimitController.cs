using Microsoft.AspNetCore.Mvc;
using RateLimiterAPI.DTOs;
using RateLimiterAPI.Services;
using RateLimiterAPI.Services.Metrics;
using System.Diagnostics;

namespace RateLimiterAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RateLimitController : ControllerBase
    {
        private readonly IRateLimitService _rateLimitService;
        private readonly IClientIdentifierService _clientIdentifierService;
        private readonly IRateLimitMetrics _metrics;

        public RateLimitController(
            IRateLimitService rateLimitService,
            IClientIdentifierService clientIdentifierService,
            IRateLimitMetrics metrics)
        {
            _rateLimitService = rateLimitService ?? throw new ArgumentNullException(nameof(rateLimitService));
            _clientIdentifierService = clientIdentifierService ?? throw new ArgumentNullException(nameof(clientIdentifierService));
            _metrics = metrics ?? throw new ArgumentNullException(nameof(metrics));
        }

        /// <summary>
        /// Checks if the current client request is allowed based on rate limits
        /// </summary>
        /// <remarks>
        /// This endpoint checks if the client identified by the ClientId header has exceeded their rate limit.
        /// If allowed, the request count is incremented. If not allowed, a 429 status is returned.
        /// </remarks>
        /// <returns>Rate limit status with remaining requests and reset time</returns>
        /// <response code="200">Request is allowed</response>
        /// <response code="429">Rate limit exceeded</response>
        /// <response code="400">ClientId header missing or invalid</response>
        /// <response code="500">Internal server error</response>
        [HttpGet("check")]
        public IActionResult CheckRateLimit()
        {
            var stopwatch = Stopwatch.StartNew();
            var endpoint = "check";
            var method = "GET";
            
            try
            {
                var clientId = _clientIdentifierService.GetClientId(HttpContext);
                var result = _rateLimitService.CheckLimit(clientId);
                
                var response = new RateLimitResponseDto
                {
                    ClientId = clientId,
                    IsAllowed = result.IsAllowed,
                    CurrentCount = result.CurrentCount,
                    RemainingRequests = result.RemainingRequests,
                    ResetTime = result.ResetTime,
                    Timestamp = DateTime.UtcNow
                };
                
                stopwatch.Stop();
                var statusCode = result.IsAllowed ? 200 : 429;
                
                // Record endpoint metrics
                _metrics.RecordEndpointUsage(endpoint, method, statusCode, stopwatch.Elapsed.TotalMilliseconds);
                
                return result.IsAllowed 
                    ? Ok(response) 
                    : StatusCode(429, response);
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                _metrics.RecordEndpointUsage(endpoint, method, 500, stopwatch.Elapsed.TotalMilliseconds);
                return StatusCode(500, new { Error = "Internal server error", Message = ex.Message });
            }
        }

        /// <summary>
        /// Gets detailed statistics for the current client
        /// </summary>
        /// <remarks>
        /// Returns comprehensive statistics including request counts, timing information,
        /// and current window details for the client identified by ClientId header.
        /// </remarks>
        /// <returns>Detailed client statistics</returns>
        /// <response code="200">Statistics returned successfully</response>
        /// <response code="400">ClientId header missing or invalid</response>
        /// <response code="500">Internal server error</response>
        [HttpGet("stats")]
        public IActionResult GetRateLimitStats()
        {
            var stopwatch = Stopwatch.StartNew();
            var endpoint = "stats";
            var method = "GET";
            
            try
            {
                var clientId = _clientIdentifierService.GetClientId(HttpContext);
                var stats = _rateLimitService.GetStatistics(clientId);
                
                var response = new RateLimitStatsResponseDto
                {
                    ClientId = stats.ClientId,
                    RequestCount = stats.RequestCount,
                    FirstRequestTime = stats.FirstRequestTime,
                    LastRequestTime = stats.LastRequestTime,
                    WindowStart = stats.WindowStart,
                    WindowEnd = stats.WindowEnd,
                    CurrentTime = DateTime.UtcNow
                };
                
                stopwatch.Stop();
                _metrics.RecordEndpointUsage(endpoint, method, 200, stopwatch.Elapsed.TotalMilliseconds);
                
                return Ok(response);
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                _metrics.RecordEndpointUsage(endpoint, method, 500, stopwatch.Elapsed.TotalMilliseconds);
                return StatusCode(500, new { Error = "Internal server error", Message = ex.Message });
            }
        }

        /// <summary>
        /// Tests rate limiting with detailed response information
        /// </summary>
        /// <remarks>
        /// This endpoint provides detailed feedback about rate limiting status.
        /// If rate limit is exceeded, it includes Retry-After header and detailed error information.
        /// Useful for testing and debugging rate limiting behavior.
        /// </remarks>
        /// <returns>Detailed test response with rate limit information</returns>
        /// <response code="200">Request is allowed with detailed information</response>
        /// <response code="429">Rate limit exceeded with retry information</response>
        /// <response code="400">ClientId header missing or invalid</response>
        /// <response code="500">Internal server error</response>
        [HttpGet("test")]
        public IActionResult TestRateLimit()
        {
            var stopwatch = Stopwatch.StartNew();
            var endpoint = "test";
            var method = "GET";
            
            try
            {
                var clientId = _clientIdentifierService.GetClientId(HttpContext);
                var result = _rateLimitService.CheckLimit(clientId);
                
                if (result.IsAllowed)
                {
                    var response = new RateLimitTestResponseDto
                    {
                        Message = "Request allowed",
                        ClientId = clientId,
                        RequestNumber = result.CurrentCount,
                        RemainingRequests = result.RemainingRequests,
                        Timestamp = DateTime.UtcNow
                    };
                    
                    stopwatch.Stop();
                    _metrics.RecordEndpointUsage(endpoint, method, 200, stopwatch.Elapsed.TotalMilliseconds);
                    
                    return Ok(response);
                }
                else
                {
                    var retryAfterSeconds = Math.Max(1, (int)(result.ResetTime - DateTime.UtcNow).TotalSeconds);
                    Response.Headers["Retry-After"] = retryAfterSeconds.ToString();
                    
                    var response = new RateLimitExceededResponseDto
                    {
                        Message = "Rate limit exceeded",
                        ClientId = clientId,
                        RequestNumber = result.CurrentCount,
                        ResetTime = result.ResetTime,
                        Timestamp = DateTime.UtcNow
                    };
                    
                    stopwatch.Stop();
                    _metrics.RecordEndpointUsage(endpoint, method, 429, stopwatch.Elapsed.TotalMilliseconds);
                    
                    return StatusCode(429, response);
                }
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                _metrics.RecordEndpointUsage(endpoint, method, 500, stopwatch.Elapsed.TotalMilliseconds);
                return StatusCode(500, new { Error = "Internal server error", Message = ex.Message });
            }
        }

        /// <summary>
        /// Gets storage statistics (Administrative endpoint)
        /// </summary>
        /// <remarks>
        /// Returns comprehensive storage statistics including total clients, active clients,
        /// memory usage estimation, and cleanup information. This endpoint requires
        /// administrative access and provides insights into system performance.
        /// </remarks>
        /// <returns>Storage statistics</returns>
        /// <response code="200">Storage statistics returned successfully</response>
        /// <response code="400">Storage statistics not available</response>
        /// <response code="500">Internal server error</response>
        [HttpGet("admin/storage-stats")]
        public IActionResult GetStorageStatistics()
        {
            try
            {
                if (_rateLimitService is not RateLimitService rateLimitService)
                {
                    return BadRequest(new { Error = "Storage statistics not available" });
                }

                var stats = rateLimitService.GetStorageStatistics();
                return Ok(stats);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Error = "Internal server error", Message = ex.Message });
            }
        }

        /// <summary>
        /// Forces cleanup of expired client data (Administrative endpoint)
        /// </summary>
        /// <remarks>
        /// Manually triggers cleanup of client data that has exceeded the retention period.
        /// By default, uses 60 minutes retention period. This helps manage memory usage
        /// and removes stale client information from the storage.
        /// </remarks>
        /// <returns>Cleanup operation results</returns>
        /// <response code="200">Cleanup completed successfully</response>
        /// <response code="400">Cleanup not available</response>
        /// <response code="500">Internal server error</response>
        [HttpPost("admin/cleanup")]
        public IActionResult ForceCleanup()
        {
            try
            {
                if (_rateLimitService is not RateLimitService rateLimitService)
                {
                    return BadRequest(new { Error = "Cleanup not available" });
                }

                var result = rateLimitService.CleanupExpiredClients(60);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Error = "Internal server error", Message = ex.Message });
            }
        }
    }
}
