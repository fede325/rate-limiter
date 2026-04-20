namespace RateLimiterAPI.Services
{
    public interface IClientIdentifierService
    {
        string GetClientId(HttpContext context);
    }
}
