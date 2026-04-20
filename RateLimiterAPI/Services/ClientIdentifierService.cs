using Microsoft.AspNetCore.Http;

namespace RateLimiterAPI.Services
{
    public class ClientIdentifierService : IClientIdentifierService
    {
        public string GetClientId(HttpContext context)
        {
            if (context == null)
                throw new ArgumentNullException(nameof(context));

            var clientId = context.Request.Headers["ClientId"].FirstOrDefault();
            
            if (string.IsNullOrEmpty(clientId) || string.IsNullOrWhiteSpace(clientId))
            {
                throw new InvalidOperationException("ClientId is required but not found in request headers.");
            }
            
            return clientId;
        }
    }
}
