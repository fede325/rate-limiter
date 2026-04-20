using Microsoft.Extensions.Logging;
using Moq;
using RateLimiterAPI.Services;
using RateLimiterAPI.Services.Metrics;
using Xunit;

namespace RateLimiterAPI.Tests.Services
{
    public class RateLimitServiceTests
    {
        private readonly Mock<IRateLimitStorage> _mockStorage;
        private readonly Mock<IRateLimitMetrics> _mockMetrics;
        private readonly RateLimitConfiguration _config;
        private readonly RateLimitService _service;

        public RateLimitServiceTests()
        {
            _mockStorage = new Mock<IRateLimitStorage>();
            _mockMetrics = new Mock<IRateLimitMetrics>();
            _config = new RateLimitConfiguration
            {
                MaxRequests = 5,
                WindowInSeconds = 60
            };
            _service = new RateLimitService(_mockStorage.Object, _config, _mockMetrics.Object);
        }

        [Fact]
        public void CheckLimit_WithValidClientId_ReturnsResult()
        {
            // Arrange
            var clientId = "test-client";
            var clientInfo = new ClientRequestInfo
            {
                RequestCount = 1,
                FirstRequestTime = DateTime.UtcNow,
                LastRequestTime = DateTime.UtcNow
            };

            _mockStorage.Setup(s => s.GetOrCreateClientInfo(clientId))
                .Returns(clientInfo);
            _mockStorage.Setup(s => s.ResetClientIfWindowExpired(clientId, clientInfo, _config.WindowInSeconds));
            _mockStorage.Setup(s => s.UpdateClientInfo(clientId, clientInfo));

            // Act
            var result = _service.CheckLimit(clientId);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.IsAllowed);
            Assert.Equal(1, result.CurrentCount);
            _mockStorage.Verify(s => s.GetOrCreateClientInfo(clientId), Times.Once);
            _mockStorage.Verify(s => s.ResetClientIfWindowExpired(clientId, clientInfo, _config.WindowInSeconds), Times.Once);
            _mockStorage.Verify(s => s.UpdateClientInfo(clientId, clientInfo), Times.Once);
        }

        [Fact]
        public void CheckLimit_WithNullClientId_ThrowsException()
        {
            // Act & Assert
            Assert.Throws<ArgumentException>(() => _service.CheckLimit(null));
        }

        [Fact]
        public void CheckLimit_WithEmptyClientId_ThrowsException()
        {
            // Act & Assert
            Assert.Throws<ArgumentException>(() => _service.CheckLimit(""));
        }

        [Fact]
        public void CheckLimit_WhenLimitExceeded_ReturnsBlocked()
        {
            // Arrange
            var clientId = "test-client";
            var clientInfo = new ClientRequestInfo
            {
                RequestCount = 5,
                FirstRequestTime = DateTime.UtcNow,
                LastRequestTime = DateTime.UtcNow
            };
            _config.MaxRequests = 4; // Set to 4 so 5 requests exceed limit

            _mockStorage.Setup(s => s.GetOrCreateClientInfo(clientId))
                .Returns(clientInfo);
            _mockStorage.Setup(s => s.ResetClientIfWindowExpired(clientId, clientInfo, _config.WindowInSeconds));
            // Note: UpdateClientInfo should NOT be called when limit exceeded

            // Act
            var result = _service.CheckLimit(clientId);

            // Assert
            Assert.NotNull(result);
            Assert.False(result.IsAllowed);
            Assert.Equal(5, result.CurrentCount); // Count should not be incremented
            Assert.Equal(0, result.RemainingRequests);
            _mockStorage.Verify(s => s.UpdateClientInfo(clientId, clientInfo), Times.Never); // Verify no increment
        }

        [Fact]
        public void CheckLimit_WhenWindowExpired_ResetsCount()
        {
            // Arrange
            var clientId = "test-client";
            var clientInfo = new ClientRequestInfo
            {
                RequestCount = 10,
                FirstRequestTime = DateTime.UtcNow.AddMinutes(-2),
                LastRequestTime = DateTime.UtcNow.AddMinutes(-2)
            };

            _mockStorage.Setup(s => s.GetOrCreateClientInfo(clientId))
                .Returns(clientInfo);
            _mockStorage.Setup(s => s.ResetClientIfWindowExpired(clientId, clientInfo, _config.WindowInSeconds))
                .Callback<string, ClientRequestInfo, int>((id, info, window) =>
                {
                    info.RequestCount = 1;
                    info.FirstRequestTime = DateTime.UtcNow;
                    info.LastRequestTime = DateTime.UtcNow;
                });
            _mockStorage.Setup(s => s.UpdateClientInfo(clientId, clientInfo));

            // Act
            var result = _service.CheckLimit(clientId);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.IsAllowed);
            Assert.Equal(1, result.CurrentCount);
            Assert.Equal(4, result.RemainingRequests);
        }

        [Fact]
        public void GetStatistics_WithValidClientId_ReturnsStats()
        {
            // Arrange
            var clientId = "test-client";
            var clientInfo = new ClientRequestInfo
            {
                RequestCount = 3,
                FirstRequestTime = DateTime.UtcNow.AddMinutes(-5),
                LastRequestTime = DateTime.UtcNow.AddMinutes(-1)
            };

            _mockStorage.Setup(s => s.GetOrCreateClientInfo(clientId))
                .Returns(clientInfo);

            // Act
            var result = _service.GetStatistics(clientId);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(clientId, result.ClientId);
            Assert.Equal(3, result.RequestCount);
            Assert.Equal(clientInfo.FirstRequestTime, result.FirstRequestTime);
            Assert.Equal(clientInfo.LastRequestTime, result.LastRequestTime);
        }

        [Fact]
        public void GetStatistics_WithNullClientId_ThrowsException()
        {
            // Act & Assert
            Assert.Throws<ArgumentException>(() => _service.GetStatistics(null));
        }

        [Fact]
        public void GetStorageStatistics_ReturnsStorageStats()
        {
            // Arrange
            var expectedStats = new StorageStatistics
            {
                TotalClients = 10,
                ActiveClients = 5,
                MemoryUsageEstimate = 2000,
                Timestamp = DateTime.UtcNow
            };

            _mockStorage.Setup(s => s.GetStorageStatistics())
                .Returns(expectedStats);

            // Act
            var result = _service.GetStorageStatistics();

            // Assert
            Assert.NotNull(result);
            Assert.Equal(expectedStats.TotalClients, result.TotalClients);
            Assert.Equal(expectedStats.ActiveClients, result.ActiveClients);
            Assert.Equal(expectedStats.MemoryUsageEstimate, result.MemoryUsageEstimate);
            _mockStorage.Verify(s => s.GetStorageStatistics(), Times.Once);
        }

        [Fact]
        public void CleanupExpiredClients_WithValidRetention_ReturnsCleanupResult()
        {
            // Arrange
            var retentionMinutes = 30;
            var expectedCleanup = new CleanupResult
            {
                RemovedClients = 3,
                RemainingClients = 7,
                CutoffTime = DateTime.UtcNow.AddMinutes(-retentionMinutes),
                Timestamp = DateTime.UtcNow
            };

            _mockStorage.Setup(s => s.CleanupExpiredClients(retentionMinutes))
                .Returns(expectedCleanup);

            // Act
            var result = _service.CleanupExpiredClients(retentionMinutes);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(expectedCleanup.RemovedClients, result.RemovedClients);
            Assert.Equal(expectedCleanup.RemainingClients, result.RemainingClients);
            _mockStorage.Verify(s => s.CleanupExpiredClients(retentionMinutes), Times.Once);
        }

        [Fact]
        public void Constructor_WithNullStorage_ThrowsException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => new RateLimitService(null, _config, _mockMetrics.Object));
        }

        [Fact]
        public void Constructor_WithNullConfig_ThrowsException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => new RateLimitService(_mockStorage.Object, null, _mockMetrics.Object));
        }

        [Fact]
        public void Constructor_WithNullMetrics_ThrowsException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => new RateLimitService(_mockStorage.Object, _config, null));
        }
    }
}
