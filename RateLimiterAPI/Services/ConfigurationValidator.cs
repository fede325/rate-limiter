using Microsoft.Extensions.Logging;
using RateLimiterAPI.Services.Metrics;

namespace RateLimiterAPI.Services
{
    public interface IConfigurationValidator
    {
        void ValidateConfiguration(RateLimitConfiguration config);
    }

    public class ConfigurationValidator : IConfigurationValidator
    {
        private readonly ILogger<ConfigurationValidator> _logger;
        private readonly IRateLimitMetrics _metrics;

        public ConfigurationValidator(IRateLimitMetrics metrics, ILogger<ConfigurationValidator> logger = null)
        {
            _metrics = metrics ?? throw new ArgumentNullException(nameof(metrics));
            _logger = logger;
        }

        public void ValidateConfiguration(RateLimitConfiguration config)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));

            var errors = new List<string>();

            if (config.MaxRequests <= 0)
            {
                errors.Add("MaxRequests must be greater than 0");
            }

            if (config.WindowInSeconds <= 0)
            {
                errors.Add("WindowInSeconds must be greater than 0");
            }

            if (config.MaxRequests > 10000)
            {
                errors.Add("MaxRequests should not exceed 10000 for performance reasons");
            }

            if (config.WindowInSeconds > 3600)
            {
                errors.Add("WindowInSeconds should not exceed 1 hour (3600 seconds)");
            }

            if (errors.Any())
            {
                var errorMessage = $"Invalid configuration: {string.Join(", ", errors)}";
                _logger?.LogError("Configuration validation failed: {ErrorMessage}", errorMessage);
                
                // Record failed validation in metrics
                _metrics.RecordConfigurationValidation(false, errorMessage);
                
                throw new ArgumentException(errorMessage);
            }

            _logger?.LogInformation("Configuration validated successfully: MaxRequests={MaxRequests}, WindowInSeconds={WindowInSeconds}", 
                config.MaxRequests, config.WindowInSeconds);
                
            // Record successful validation in metrics
            _metrics.RecordConfigurationValidation(true);
        }
    }
}
