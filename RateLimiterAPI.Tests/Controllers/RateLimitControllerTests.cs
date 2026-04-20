using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using RateLimiterAPI.Controllers;
using RateLimiterAPI.Services;
using RateLimiterAPI.Services.Metrics;
using Xunit;

namespace RateLimiterAPI.Tests.Controllers
{
    public class RateLimitControllerTests
    {
        private readonly Mock<IRateLimitService> _mockRateLimitService;
        private readonly Mock<IClientIdentifierService> _mockClientIdentifierService;
        private readonly RateLimitController _controller;

        public RateLimitControllerTests()
        {
            _mockRateLimitService = new Mock<IRateLimitService>();
            _mockClientIdentifierService = new Mock<IClientIdentifierService>();
            var mockMetrics = new Mock<IRateLimitMetrics>();
            _controller = new RateLimitController(_mockRateLimitService.Object, _mockClientIdentifierService.Object, mockMetrics.Object);
            SetupControllerContext();
        }

        private void SetupControllerContext()
        {
            var httpContext = new Mock<HttpContext>();
            var request = new Mock<HttpRequest>();
            var headers = new HeaderDictionary();
            var response = new Mock<HttpResponse>();
            var responseHeaders = new HeaderDictionary();
            var connection = new Mock<ConnectionInfo>();

            connection.Setup(c => c.RemoteIpAddress).Returns(System.Net.IPAddress.Parse("127.0.0.1"));
            request.Setup(r => r.Headers).Returns(headers);
            response.Setup(r => r.Headers).Returns(responseHeaders);

            httpContext.Setup(c => c.Request).Returns(request.Object);
            httpContext.Setup(c => c.Response).Returns(response.Object);
            httpContext.Setup(c => c.Connection).Returns(connection.Object);

            _mockClientIdentifierService.Setup(x => x.GetClientId(httpContext.Object))
                .Returns("127.0.0.1");

            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = httpContext.Object
            };
        }

        [Fact]
        public void CheckRateLimit_WhenAllowed_ReturnsOk()
        {
            // Arrange
            var clientId = "::1";
            var rateLimitResult = new RateLimitResult
            {
                IsAllowed = true,
                CurrentCount = 1,
                RemainingRequests = 9,
                ResetTime = DateTime.UtcNow.AddSeconds(60)
            };

            _mockRateLimitService.Setup(x => x.CheckLimit(It.IsAny<string>()))
                .Returns(rateLimitResult);

            // Act
            var result = _controller.CheckRateLimit() as OkObjectResult;

            // Assert
            Assert.NotNull(result);
            Assert.Equal(200, result.StatusCode);
        }

        [Fact]
        public void CheckRateLimit_WhenBlocked_Returns429()
        {
            // Arrange
            var rateLimitResult = new RateLimitResult
            {
                IsAllowed = false,
                CurrentCount = 10,
                RemainingRequests = 0,
                ResetTime = DateTime.UtcNow.AddSeconds(60)
            };

            _mockRateLimitService.Setup(x => x.CheckLimit(It.IsAny<string>()))
                .Returns(rateLimitResult);

            // Act
            var result = _controller.CheckRateLimit() as ObjectResult;

            // Assert
            Assert.NotNull(result);
            Assert.Equal(429, result.StatusCode);
        }

        [Fact]
        public void GetRateLimitStats_ReturnsOk()
        {
            // Arrange
            var clientStats = new ClientStatistics
            {
                ClientId = "::1",
                RequestCount = 5,
                FirstRequestTime = DateTime.UtcNow.AddMinutes(-5),
                LastRequestTime = DateTime.UtcNow.AddMinutes(-1),
                WindowStart = DateTime.UtcNow.AddMinutes(-5),
                WindowEnd = DateTime.UtcNow.AddMinutes(-4)
            };

            _mockRateLimitService.Setup(x => x.GetStatistics(It.IsAny<string>()))
                .Returns(clientStats);

            // Act
            var result = _controller.GetRateLimitStats() as OkObjectResult;

            // Assert
            Assert.NotNull(result);
            Assert.Equal(200, result.StatusCode);
        }

        [Fact]
        public void TestRateLimit_WhenAllowed_ReturnsOk()
        {
            // Arrange
            var rateLimitResult = new RateLimitResult
            {
                IsAllowed = true,
                CurrentCount = 3,
                RemainingRequests = 7,
                ResetTime = DateTime.UtcNow.AddSeconds(60)
            };

            _mockRateLimitService.Setup(x => x.CheckLimit(It.IsAny<string>()))
                .Returns(rateLimitResult);

            // Act
            var result = _controller.TestRateLimit() as OkObjectResult;

            // Assert
            Assert.NotNull(result);
            Assert.Equal(200, result.StatusCode);
        }

        [Fact]
        public void TestRateLimit_WhenBlocked_Returns429()
        {
            // Arrange
            var rateLimitResult = new RateLimitResult
            {
                IsAllowed = false,
                CurrentCount = 10,
                RemainingRequests = 0,
                ResetTime = DateTime.UtcNow.AddSeconds(60)
            };

            _mockRateLimitService.Setup(x => x.CheckLimit(It.IsAny<string>()))
                .Returns(rateLimitResult);

            // Act
            var result = _controller.TestRateLimit() as ObjectResult;

            // Assert
            Assert.NotNull(result);
            Assert.Equal(429, result.StatusCode);
        }
    }
}
