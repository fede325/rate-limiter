using RateLimiterAPI.Services;
using Xunit;

namespace RateLimiterAPI.Tests.Services
{
    public class RateLimitStorageTests
    {
        private readonly RateLimitStorage _storage;

        public RateLimitStorageTests()
        {
            _storage = new RateLimitStorage();
        }

        [Fact]
        public void GetOrCreateClientInfo_WithNewClient_CreatesNewInfo()
        {
            // Arrange
            var clientId = "new-client";

            // Act
            var result = _storage.GetOrCreateClientInfo(clientId);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(0, result.RequestCount);
            Assert.True(result.FirstRequestTime > DateTime.MinValue);
            Assert.True(result.LastRequestTime > DateTime.MinValue);
        }

        [Fact]
        public void GetOrCreateClientInfo_WithExistingClient_ReturnsSameInfo()
        {
            // Arrange
            var clientId = "existing-client";
            var firstResult = _storage.GetOrCreateClientInfo(clientId);
            firstResult.RequestCount = 5;

            // Act
            var secondResult = _storage.GetOrCreateClientInfo(clientId);

            // Assert
            Assert.Same(firstResult, secondResult);
            Assert.Equal(5, secondResult.RequestCount);
        }

        [Fact]
        public void GetOrCreateClientInfo_WithNullClientId_ThrowsException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => _storage.GetOrCreateClientInfo(null));
        }

        [Fact]
        public void UpdateClientInfo_IncrementsRequestCount()
        {
            // Arrange
            var clientId = "test-client";
            var info = _storage.GetOrCreateClientInfo(clientId);
            var originalCount = info.RequestCount;
            var originalLastRequestTime = info.LastRequestTime;

            // Act
            System.Threading.Thread.Sleep(1); // Ensure time difference
            _storage.UpdateClientInfo(clientId, info);

            // Assert
            Assert.Equal(originalCount + 1, info.RequestCount);
            Assert.True(info.LastRequestTime > originalLastRequestTime);
        }

        [Fact]
        public void ResetClientIfWindowExpired_WhenWindowExpired_ResetsClient()
        {
            // Arrange
            var clientId = "test-client";
            var info = new ClientRequestInfo
            {
                RequestCount = 10,
                FirstRequestTime = DateTime.UtcNow.AddMinutes(-2),
                LastRequestTime = DateTime.UtcNow.AddMinutes(-2)
            };
            var windowInSeconds = 60;

            // Act
            _storage.ResetClientIfWindowExpired(clientId, info, windowInSeconds);

            // Assert
            Assert.Equal(1, info.RequestCount);
            var now = DateTime.UtcNow;
            Assert.True((now - info.FirstRequestTime).TotalSeconds < 1);
            Assert.True((now - info.LastRequestTime).TotalSeconds < 1);
        }

        [Fact]
        public void ResetClientIfWindowExpired_WhenWindowNotExpired_DoesNotReset()
        {
            // Arrange
            var clientId = "test-client";
            var info = new ClientRequestInfo
            {
                RequestCount = 5,
                FirstRequestTime = DateTime.UtcNow.AddSeconds(-30),
                LastRequestTime = DateTime.UtcNow.AddSeconds(-30)
            };
            var windowInSeconds = 60;

            // Act
            _storage.ResetClientIfWindowExpired(clientId, info, windowInSeconds);

            // Assert
            Assert.Equal(5, info.RequestCount);
        }

        [Fact]
        public void GetStorageStatistics_ReturnsAccurateStats()
        {
            // Arrange
            var clientId1 = "client1";
            var clientId2 = "client2";
            var clientId3 = "client3";

            _storage.GetOrCreateClientInfo(clientId1);
            _storage.GetOrCreateClientInfo(clientId2);
            _storage.GetOrCreateClientInfo(clientId3);

            // Act
            var stats = _storage.GetStorageStatistics();

            // Assert
            Assert.Equal(3, stats.TotalClients);
            Assert.True(stats.ActiveClients >= 0 && stats.ActiveClients <= 3);
            Assert.True(stats.MemoryUsageEstimate > 0);
            Assert.True(stats.Timestamp > DateTime.MinValue);
        }

        [Fact]
        public void CleanupExpiredClients_WithExpiredClients_RemovesThem()
        {
            // Arrange
            var activeClientId = "active-client";
            var expiredClientId = "expired-client";

            var activeInfo = _storage.GetOrCreateClientInfo(activeClientId);
            var expiredInfo = _storage.GetOrCreateClientInfo(expiredClientId);

            // Simulate expired client
            expiredInfo.LastRequestTime = DateTime.UtcNow.AddMinutes(-10);

            // Act
            var result = _storage.CleanupExpiredClients(5);

            // Assert
            Assert.Equal(1, result.RemovedClients);
            Assert.Equal(1, result.RemainingClients);
            Assert.True(result.CutoffTime < DateTime.UtcNow);
            Assert.True(result.Timestamp > DateTime.MinValue);

            // Verify active client still exists
            var activeClientInfo = _storage.GetOrCreateClientInfo(activeClientId);
            Assert.Same(activeInfo, activeClientInfo);

            // Verify expired client was removed
            var expiredClientInfo = _storage.GetOrCreateClientInfo(expiredClientId);
            Assert.NotSame(expiredInfo, expiredClientInfo);
            Assert.Equal(0, expiredClientInfo.RequestCount);
        }

        [Fact]
        public void CleanupExpiredClients_WithNoExpiredClients_DoesNothing()
        {
            // Arrange
            var clientId1 = "client1";
            var clientId2 = "client2";

            _storage.GetOrCreateClientInfo(clientId1);
            _storage.GetOrCreateClientInfo(clientId2);

            // Act
            var result = _storage.CleanupExpiredClients(60);

            // Assert
            Assert.Equal(0, result.RemovedClients);
            Assert.Equal(2, result.RemainingClients);
        }

        [Fact]
        public void CleanupExpiredClients_WithAllExpiredClients_RemovesAll()
        {
            // Arrange
            var clientId1 = "client1";
            var clientId2 = "client2";

            var info1 = _storage.GetOrCreateClientInfo(clientId1);
            var info2 = _storage.GetOrCreateClientInfo(clientId2);

            // Simulate expired clients
            info1.LastRequestTime = DateTime.UtcNow.AddMinutes(-10);
            info2.LastRequestTime = DateTime.UtcNow.AddMinutes(-15);

            // Act
            var result = _storage.CleanupExpiredClients(5);

            // Assert
            Assert.Equal(2, result.RemovedClients);
            Assert.Equal(0, result.RemainingClients);
        }

        [Fact]
        public async Task ConcurrentAccess_MultipleThreads_HandlesCorrectly()
        {
            // Arrange
            var clientId = "concurrent-client";
            var tasks = new List<Task>();
            var random = new Random();

            // Act - Simulate concurrent access
            for (int i = 0; i < 10; i++)
            {
                tasks.Add(Task.Run(async () =>
                {
                    for (int j = 0; j < 100; j++)
                    {
                        var info = _storage.GetOrCreateClientInfo(clientId);
                        _storage.UpdateClientInfo(clientId, info);
                        await Task.Delay(random.Next(1, 5));
                    }
                }));
            }

            await Task.WhenAll(tasks);

            // Assert
            var finalInfo = _storage.GetOrCreateClientInfo(clientId);
            Assert.True(finalInfo.RequestCount >= 900 && finalInfo.RequestCount <= 1000, 
                $"Expected count between 900-1000, got {finalInfo.RequestCount}");
        }
    }
}
