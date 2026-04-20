namespace RateLimiterAPI.Services
{
    public interface IRateLimitStorage
    {
        ClientRequestInfo GetOrCreateClientInfo(string clientId);
        void UpdateClientInfo(string clientId, ClientRequestInfo info);
        bool ResetClientIfWindowExpired(string clientId, ClientRequestInfo info, int windowInSeconds);
        StorageStatistics GetStorageStatistics();
        CleanupResult CleanupExpiredClients(int retentionMinutes);
    }
}
