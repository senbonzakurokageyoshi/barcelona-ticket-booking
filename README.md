# Task Management System Microservice

A RESTful API microservice for managing tasks (bug reports and feature requests) built with ASP.NET Core 8.0, demonstrating advanced C# features, event-driven architecture, and containerization.

## 🎯 Features

### Block 1: Core Domain Models
- ✅ Abstract `BaseTask` class with proper encapsulation
- ✅ Derived classes: `BugReportTask` and `FeatureRequestTask`
- ✅ Event-driven architecture with `OnTaskCompleted` event
- ✅ LINQ-based `TaskFilterService` for advanced filtering
- ✅ Modern C# features: Records, Pattern Matching, Init-only properties

### Block 2: Web API
- ✅ RESTful API with ASP.NET Core
- ✅ Dependency Injection pattern
- ✅ In-memory repository implementation
- ✅ Swagger/OpenAPI documentation
- ✅ Health checks endpoint

### Block 3: Integration & Deployment
- ✅ Multi-stage Dockerfile for optimized builds
- ✅ Docker Compose configuration
- ✅ Notification integration strategy documentation
- ✅ Production-ready containerization

## 🚀 Quick Start

### Prerequisites
- .NET 8.0 SDK
- Docker and Docker Compose (for containerized deployment)

### Running Locally (without Docker)

```bash
cd TaskManagementApi
dotnet restore
dotnet run
```

The API will be available at `http://localhost:5000`

### Running with Docker Compose

```bash
# Build and start the service
docker-compose up --build

# Or run in detached mode
docker-compose up -d --build

# View logs
docker-compose logs -f

# Stop the service
docker-compose down
```

The API will be available at `http://localhost:5000`

### Building Docker Image Manually

```bash
# Build the image
docker build -t taskmanagement-api:latest .

# Run the container
docker run -p 5000:8080 taskmanagement-api:latest
```

## 📚 API Endpoints

### Get All Tasks
```http
GET /api/tasks
```

### Create Bug Report
```http
POST /api/tasks/bug
Content-Type: application/json

{
  "title": "Login button not working",
  "severityLevel": "High"
}
```

**Severity Levels:** `Low`, `Medium`, `High`, `Critical`

### Complete Task
```http
PUT /api/tasks/{id}/complete
```

### Health Check
```http
GET /health
```

## 🏗️ Architecture

### Project Structure
```
TaskManagementApi/
├── Controllers/          # API endpoints
├── Models/              # Domain models and DTOs
├── Repositories/        # Data access layer
├── Services/            # Business logic
└── Program.cs           # Application entry point
```

### Design Patterns
- **Repository Pattern**: Abstraction over data access
- **Dependency Injection**: Loose coupling and testability
- **Event-Driven Architecture**: Decoupled task completion notifications
- **DTO Pattern**: Separation of API contracts from domain models

## 🔧 Technology Stack

- **Framework**: ASP.NET Core 8.0
- **Language**: C# 12 with modern features
- **API Documentation**: Swagger/OpenAPI
- **Containerization**: Docker with multi-stage builds
- **Orchestration**: Docker Compose

## 📖 Documentation

- [Notification Integration Strategy](NOTIFICATION_STRATEGY.md) - Detailed explanation of asynchronous integration patterns for future NotificationService implementation

## 🧪 Testing the API

### Using Swagger UI
Navigate to `http://localhost:5000/swagger` to access the interactive API documentation.

### Using curl

```bash
# Get all tasks
curl http://localhost:5000/api/tasks

# Create a bug report
curl -X POST http://localhost:5000/api/tasks/bug \
  -H "Content-Type: application/json" \
  -d '{"title":"Critical bug","severityLevel":"Critical"}'

# Complete a task (replace {id} with actual task ID)
curl -X PUT http://localhost:5000/api/tasks/{id}/complete

# Health check
curl http://localhost:5000/health
```

## 🐳 Docker Details

### Multi-Stage Build
The Dockerfile uses a three-stage build process:
1. **Build Stage**: Uses SDK image to restore and build the application
2. **Publish Stage**: Creates optimized release build
3. **Runtime Stage**: Uses lightweight ASP.NET runtime image (~200MB vs ~700MB SDK)

### Security Features
- Non-root user execution
- Minimal attack surface with runtime-only image
- Health checks for container orchestration

## 🔮 Future Enhancements

- [ ] Implement NotificationService with RabbitMQ integration
- [ ] Add authentication and authorization
- [ ] Implement persistent storage (PostgreSQL/SQL Server)
- [ ] Add comprehensive unit and integration tests
- [ ] Implement API versioning
- [ ] Add rate limiting and caching
- [ ] Kubernetes deployment manifests

## 📝 Assignment Requirements

This project fulfills all requirements of the Task Management System Microservice assignment:

- ✅ **Block 1**: Abstract base class, inheritance, delegates, events, LINQ filtering
- ✅ **Block 2**: Web API with DI, repository pattern, proper architecture
- ✅ **Block 3**: Integration strategy documentation, Dockerfile, docker-compose.yml

## 👨‍💻 Development

### Code Quality
- Modern C# 12 features (records, pattern matching, init-only properties)
- Async/await for all I/O operations
- Proper encapsulation and SOLID principles
- XML documentation comments

### Modern C# Features Used
- `record` types for DTOs and results
- `init` accessors for immutable properties
- `required` modifier for mandatory properties
- Pattern matching with `is` and type checks
- Nullable reference types enabled
- Top-level statements in Program.cs

## 📄 License

This project is created for educational purposes as part of a distributed systems course.

---

**Built with ❤️ using ASP.NET Core 8.0**
