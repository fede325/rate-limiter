# Rate Limiter API

A comprehensive, production-ready rate limiting API built with .NET 10.0, featuring advanced metrics collection, Swagger documentation, and comprehensive testing.

## 🚀 Features

### Core Rate Limiting
- **Fixed Window Algorithm**: Efficient rate limiting with configurable windows
- **Thread-Safe Storage**: Concurrent access support with `ConcurrentDictionary`
- **Client Identification**: Header-based client identification with validation
- **Configuration Management**: Validated configuration with startup validation

### Advanced Metrics System
- **Real-time Metrics**: Comprehensive collection of request statistics
- **Prometheus Integration**: Export metrics in Prometheus format
- **Performance Tracking**: Endpoint performance and system health monitoring
- **Client Analytics**: Per-client request patterns and behavior analysis

### API Documentation
- **Swagger UI**: Interactive API documentation as default landing page
- **OpenAPI Specification**: Complete API specification for integration
- **HTTP Testing**: Built-in HTTP file for endpoint testing

### Production Features
- **Comprehensive Logging**: Structured logging at appropriate levels
- **Error Handling**: Robust validation and error management
- **Cleanup Operations**: Automatic and manual cleanup of expired data
- **Health Monitoring**: System health and performance indicators

## 📋 API Endpoints

### Rate Limiting
- `GET /api/ratelimit/check` - Check rate limit status
- `GET /api/ratelimit/stats` - Get client statistics
- `GET /api/ratelimit/test` - Test endpoint with detailed response

### Administration
- `GET /api/ratelimit/admin/storage-stats` - Storage statistics
- `POST /api/ratelimit/admin/cleanup` - Manual cleanup trigger

### Metrics
- `GET /api/metrics/summary` - Comprehensive metrics summary
- `GET /api/metrics/prometheus` - Prometheus-formatted metrics

## 🏗️ Architecture

### SOLID Principles
- **Single Responsibility**: Each service has a focused purpose
- **Open/Closed**: Extensible design with interface-based architecture
- **Liskov Substitution**: Proper inheritance and interface implementation
- **Interface Segregation**: Focused interfaces for specific concerns
- **Dependency Inversion**: Dependency injection throughout

### Key Components
- **RateLimitService**: Core business logic and rate limiting algorithm
- **RateLimitStorage**: Thread-safe in-memory storage with cleanup
- **ClientIdentifierService**: Header-based client identification
- **ConfigurationValidator**: Early configuration validation
- **RateLimitMetrics**: Comprehensive metrics collection system

## 🧪 Testing

### Coverage
- **37 Unit Tests**: 100% pass rate covering all components
- **Component Testing**: Individual service testing with proper mocking
- **Integration Testing**: End-to-end API testing
- **Edge Case Testing**: Comprehensive error condition testing

### Test Categories
- RateLimitService: Core logic and business rules
- RateLimitStorage: Thread safety and data management
- ClientIdentifierService: Client identification and validation
- RateLimitController: API endpoints and HTTP responses

## ⚙️ Configuration

### appsettings.json
```json
{
  "RateLimit": {
    "MaxRequests": 4,
    "WindowInSeconds": 60,
    "CleanupIntervalMinutes": 30,
    "DataRetentionMinutes": 120
  }
}
```

### Environment Variables
- `ASPNETCORE_ENVIRONMENT`: Development/Production
- Custom configuration through environment variables supported

## 🚀 Getting Started

### Prerequisites
- .NET 10.0 SDK
- Visual Studio 2022 or VS Code
- Git for version control

### Installation
1. Clone the repository
2. Restore dependencies: `dotnet restore`
3. Run the application: `dotnet run`
4. Access Swagger UI: `http://localhost:5277`

### Development
- **Build**: `dotnet build`
- **Test**: `dotnet test`
- **Run**: `dotnet run --project RateLimiterAPI`

## 📊 Metrics & Monitoring

### Available Metrics
- Request counts (total, allowed, blocked)
- Client statistics and patterns
- Endpoint performance metrics
- System health indicators
- Storage usage and cleanup statistics

### Integration
- **Prometheus**: `/api/metrics/prometheus` endpoint
- **Grafana**: Compatible dashboard configuration
- **Alerting**: Threshold-based alerting support

## 🔧 Development Guidelines

### Code Quality
- **Clean Architecture**: Separation of concerns and dependency injection
- **Error Handling**: Comprehensive validation and error responses
- **Logging**: Structured logging with appropriate levels
- **Testing**: High test coverage with meaningful assertions

### Performance
- **Thread Safety**: Concurrent access patterns throughout
- **Memory Management**: Efficient cleanup and resource management
- **Scalability**: Designed for high-throughput scenarios

## 📝 API Usage

### Rate Limiting
```http
GET /api/ratelimit/check
ClientId: your-client-id
```

### Metrics
```http
GET /api/metrics/summary
```

### Prometheus
```http
GET /api/metrics/prometheus
```

## 🛠️ Technologies

- **.NET 10.0**: Latest .NET framework
- **ASP.NET Core**: Web API framework
- **Swashbuckle**: Swagger/OpenAPI documentation
- **xUnit**: Unit testing framework
- **Moq**: Mocking framework
- **ConcurrentDictionary**: Thread-safe collections

## 📄 License

This project is open source and available under the MIT License.

## 🤝 Contributing

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Add tests for new functionality
5. Submit a pull request

## 📞 Support

For issues and questions:
- Check the existing issues
- Create new issues with detailed descriptions
- Include logs and reproduction steps

---

**Built with ❤️ using .NET and modern development practices**
