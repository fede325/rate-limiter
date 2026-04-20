using System.Collections.Concurrent;

namespace RateLimiterAPI.Services
{
    public class RateLimitStorage : IRateLimitStorage
    {
        private readonly ConcurrentDictionary<string, ClientRequestInfo> _clients;
        private readonly object _cleanupLock = new object();

        public RateLimitStorage()
        {
            _clients = new ConcurrentDictionary<string, ClientRequestInfo>();
        }

        public ClientRequestInfo GetOrCreateClientInfo(string clientId)
        {
            return _clients.GetOrAdd(clientId, _ => new ClientRequestInfo
            {
                RequestCount = 0,
                FirstRequestTime = DateTime.UtcNow,
                LastRequestTime = DateTime.UtcNow
            });
        }

        public void UpdateClientInfo(string clientId, ClientRequestInfo info)
        {
            info.RequestCount++;
            info.LastRequestTime = DateTime.UtcNow;
        }

        public bool ResetClientIfWindowExpired(string clientId, ClientRequestInfo info, int windowInSeconds)
        {
            var now = DateTime.UtcNow;
            if ((now - info.FirstRequestTime).TotalSeconds > windowInSeconds)
            {
                info.RequestCount = 1;
                info.FirstRequestTime = now;
                info.LastRequestTime = now;
                return true;
            }
            return false;
        }

        public StorageStatistics GetStorageStatistics()
        {
            return new StorageStatistics
            {
                TotalClients = _clients.Count,
                ActiveClients = _clients.Values.Count(c => 
                    (DateTime.UtcNow - c.LastRequestTime).TotalMinutes < 5),
                MemoryUsageEstimate = EstimateMemoryUsage(),
                LastCleanupTime = DateTime.UtcNow,
                Timestamp = DateTime.UtcNow
            };
        }

        public CleanupResult CleanupExpiredClients(int retentionMinutes)
        {
            var cutoffTime = DateTime.UtcNow.AddMinutes(-retentionMinutes);
            var removedCount = 0;

            lock (_cleanupLock)
            {
                var expiredKeys = new List<string>();
                
                foreach (var kvp in _clients)
                {
                    if (kvp.Value.LastRequestTime < cutoffTime)
                    {
                        expiredKeys.Add(kvp.Key);
                    }
                }

                foreach (var key in expiredKeys)
                {
                    _clients.TryRemove(key, out _);
                    removedCount++;
                }
            }

            return new CleanupResult
            {
                RemovedClients = removedCount,
                RemainingClients = _clients.Count,
                CutoffTime = cutoffTime,
                Timestamp = DateTime.UtcNow
            };
        }

        private long EstimateMemoryUsage()
        {
            // Rough estimation: each client entry ~200 bytes
            return _clients.Count * 200L;
        }
    }

    public class StorageStatistics
    {
        public int TotalClients { get; set; }
        public int ActiveClients { get; set; }
        public long MemoryUsageEstimate { get; set; }
        public DateTime LastCleanupTime { get; set; }
        public DateTime Timestamp { get; set; }
    }

    public class CleanupResult
    {
        public int RemovedClients { get; set; }
        public int RemainingClients { get; set; }
        public DateTime CutoffTime { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
