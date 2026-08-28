# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY PharmacyManagementSystem.slnx ./
COPY src/PharmacyManagementSystem.Api/PharmacyManagementSystem.Api.csproj src/PharmacyManagementSystem.Api/
COPY src/PharmacyManagementSystem.Application/PharmacyManagementSystem.Application.csproj src/PharmacyManagementSystem.Application/
COPY src/PharmacyManagementSystem.Domain/PharmacyManagementSystem.Domain.csproj src/PharmacyManagementSystem.Domain/
COPY src/PharmacyManagementSystem.Infrastructure/PharmacyManagementSystem.Infrastructure.csproj src/PharmacyManagementSystem.Infrastructure/

RUN dotnet restore src/PharmacyManagementSystem.Api/PharmacyManagementSystem.Api.csproj

COPY src/ ./src/

RUN dotnet publish src/PharmacyManagementSystem.Api/PharmacyManagementSystem.Api.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:8080
ENV DOTNET_EnableDiagnostics=0

USER root
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/* \
    && groupadd -r appuser \
    && useradd -r -g appuser appuser \
    && chown -R appuser /app
USER appuser

COPY --from=build /app/publish .

EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=5s --start-period=20s --retries=3 \
  CMD curl -f http://localhost:8080/health/live || exit 1

ENTRYPOINT ["dotnet", "PharmacyManagementSystem.Api.dll"]
