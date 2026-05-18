# Stage 1: Build and publish
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project files for restore (layer-cache friendly)
COPY src/TicketBooking.Shared/TicketBooking.Shared.csproj src/TicketBooking.Shared/
COPY src/TicketBooking.Contracts/TicketBooking.Contracts.csproj src/TicketBooking.Contracts/
COPY src/CatalogService/CatalogService.csproj src/CatalogService/

RUN dotnet restore src/CatalogService/CatalogService.csproj

# Copy source and publish
COPY src/TicketBooking.Shared/ src/TicketBooking.Shared/
COPY src/TicketBooking.Contracts/ src/TicketBooking.Contracts/
COPY src/CatalogService/ src/CatalogService/

RUN dotnet publish src/CatalogService/CatalogService.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# Stage 2: Runtime image
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 8080
ENTRYPOINT ["dotnet", "CatalogService.dll"]
