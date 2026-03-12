# Multi-stage Dockerfile for TaskManagementApi
# Stage 1: Build stage using SDK
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy csproj and restore dependencies (cached layer)
COPY TaskManagementApi/TaskManagementApi.csproj TaskManagementApi/
RUN dotnet restore "TaskManagementApi/TaskManagementApi.csproj"

# Copy the rest of the source code
COPY TaskManagementApi/ TaskManagementApi/

# Build the application
WORKDIR /src/TaskManagementApi
RUN dotnet build "TaskManagementApi.csproj" -c Release -o /app/build

# Stage 2: Publish stage
FROM build AS publish
RUN dotnet publish "TaskManagementApi.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Stage 3: Runtime stage using lightweight ASP.NET runtime image
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# Create a non-root user for security
RUN adduser --disabled-password --gecos "" appuser && chown -R appuser /app
USER appuser

# Copy published application from publish stage
COPY --from=publish /app/publish .

# Expose port 8080 (non-privileged port)
EXPOSE 8080

# Set environment variables
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

# Health check
HEALTHCHECK --interval=30s --timeout=3s --start-period=5s --retries=3 \
  CMD curl -f http://localhost:8080/health || exit 1

# Run the application
ENTRYPOINT ["dotnet", "TaskManagementApi.dll"]
