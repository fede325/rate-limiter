using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Moq;
using RateLimiterAPI.Services;
using Xunit;

namespace RateLimiterAPI.Tests.Services
{
    public class ClientIdentifierServiceTests
    {
        private readonly ClientIdentifierService _service;

        public ClientIdentifierServiceTests()
        {
            _service = new ClientIdentifierService();
        }

        [Fact]
        public void GetClientId_WithValidClientIdHeader_ReturnsClientId()
        {
            // Arrange
            var expectedClientId = "test-client-123";
            var httpContext = CreateHttpContextWithClientId(expectedClientId);

            // Act
            var result = _service.GetClientId(httpContext);

            // Assert
            Assert.Equal(expectedClientId, result);
        }

        [Fact]
        public void GetClientId_WithNullHttpContext_ThrowsException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => _service.GetClientId(null));
        }

        [Fact]
        public void GetClientId_WithMissingClientIdHeader_ThrowsException()
        {
            // Arrange
            var httpContext = CreateHttpContextWithClientId(null);

            // Act & Assert
            var exception = Assert.Throws<InvalidOperationException>(() => _service.GetClientId(httpContext));
            Assert.Equal("ClientId is required but not found in request headers.", exception.Message);
        }

        [Fact]
        public void GetClientId_WithEmptyClientIdHeader_ThrowsException()
        {
            // Arrange
            var httpContext = CreateHttpContextWithClientId("");

            // Act & Assert
            var exception = Assert.Throws<InvalidOperationException>(() => _service.GetClientId(httpContext));
            Assert.Equal("ClientId is required but not found in request headers.", exception.Message);
        }

        [Fact]
        public void GetClientId_WithWhitespaceClientIdHeader_ThrowsException()
        {
            // Arrange
            var httpContext = CreateHttpContextWithClientId("   ");

            // Act & Assert
            var exception = Assert.Throws<InvalidOperationException>(() => _service.GetClientId(httpContext));
            Assert.Equal("ClientId is required but not found in request headers.", exception.Message);
        }

        [Fact]
        public void GetClientId_WithMultipleClientIdValues_ReturnsFirst()
        {
            // Arrange
            var headerValues = new[] { "first-client", "second-client" };
            var httpContext = CreateHttpContextWithClientIdValues(headerValues);

            // Act
            var result = _service.GetClientId(httpContext);

            // Assert
            Assert.Equal("first-client", result);
        }

        [Fact]
        public void GetClientId_WithSpecialCharactersInClientId_ReturnsClientId()
        {
            // Arrange
            var expectedClientId = "client-123_abc.def@domain";
            var httpContext = CreateHttpContextWithClientId(expectedClientId);

            // Act
            var result = _service.GetClientId(httpContext);

            // Assert
            Assert.Equal(expectedClientId, result);
        }

        [Fact]
        public void GetClientId_WithLongClientId_ReturnsClientId()
        {
            // Arrange
            var expectedClientId = new string('a', 1000);
            var httpContext = CreateHttpContextWithClientId(expectedClientId);

            // Act
            var result = _service.GetClientId(httpContext);

            // Assert
            Assert.Equal(expectedClientId, result);
        }

        [Fact]
        public void GetClientId_WithUnicodeClientId_ReturnsClientId()
        {
            // Arrange
            var expectedClientId = "client-ñáéíóú-123";
            var httpContext = CreateHttpContextWithClientId(expectedClientId);

            // Act
            var result = _service.GetClientId(httpContext);

            // Assert
            Assert.Equal(expectedClientId, result);
        }

        private HttpContext CreateHttpContextWithClientId(string clientId)
        {
            var httpContext = new Mock<HttpContext>();
            var request = new Mock<HttpRequest>();
            var headers = new HeaderDictionary();

            if (!string.IsNullOrEmpty(clientId))
            {
                headers["ClientId"] = clientId;
            }

            request.Setup(r => r.Headers).Returns(headers);
            httpContext.Setup(c => c.Request).Returns(request.Object);

            return httpContext.Object;
        }

        private HttpContext CreateHttpContextWithClientIdValues(string[] clientIdValues)
        {
            var httpContext = new Mock<HttpContext>();
            var request = new Mock<HttpRequest>();
            var headers = new HeaderDictionary();

            headers["ClientId"] = clientIdValues;

            request.Setup(r => r.Headers).Returns(headers);
            httpContext.Setup(c => c.Request).Returns(request.Object);

            return httpContext.Object;
        }
    }
}
