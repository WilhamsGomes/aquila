FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

COPY src/Aquila.Domain/Aquila.Domain.csproj src/Aquila.Domain/
COPY src/Aquila.Application/Aquila.Application.csproj src/Aquila.Application/
COPY src/Aquila.Infrastructure/Aquila.Infrastructure.csproj src/Aquila.Infrastructure/
COPY src/Aquila.Api/Aquila.Api.csproj src/Aquila.Api/
RUN dotnet restore src/Aquila.Api/Aquila.Api.csproj

COPY src/ src/
RUN dotnet publish src/Aquila.Api/Aquila.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app \
    -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

RUN apt-get update \
    && apt-get install --yes --no-install-recommends curl \
    && apt-get clean \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_ENVIRONMENT=Production

EXPOSE 8080
USER $APP_UID

HEALTHCHECK --interval=10s --timeout=3s --start-period=30s --retries=5 \
    CMD curl --fail --silent http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "Aquila.Api.dll"]
