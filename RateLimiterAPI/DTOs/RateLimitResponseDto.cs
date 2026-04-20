namespace RateLimiterAPI.DTOs
{
    public class RateLimitResponseDto
    {
        public string ClientId { get; set; } = string.Empty;
        public bool IsAllowed { get; set; }
        public int CurrentCount { get; set; }
        public int RemainingRequests { get; set; }
        public DateTime ResetTime { get; set; }
        public DateTime Timestamp { get; set; }
    }

    public class RateLimitStatsResponseDto
    {
        public string ClientId { get; set; } = string.Empty;
        public int RequestCount { get; set; }
        public DateTime? FirstRequestTime { get; set; }
        public DateTime? LastRequestTime { get; set; }
        public DateTime WindowStart { get; set; }
        public DateTime WindowEnd { get; set; }
        public DateTime CurrentTime { get; set; }
    }

    public class RateLimitTestResponseDto
    {
        public string Message { get; set; } = string.Empty;
        public string ClientId { get; set; } = string.Empty;
        public int RequestNumber { get; set; }
        public int RemainingRequests { get; set; }
        public DateTime Timestamp { get; set; }
    }

    public class RateLimitExceededResponseDto
    {
        public string Message { get; set; } = string.Empty;
        public string ClientId { get; set; } = string.Empty;
        public int RequestNumber { get; set; }
        public DateTime ResetTime { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
