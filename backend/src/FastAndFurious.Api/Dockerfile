# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props ./
COPY src/FastAndFurious.Domain/FastAndFurious.Domain.csproj src/FastAndFurious.Domain/
COPY src/FastAndFurious.Application/FastAndFurious.Application.csproj src/FastAndFurious.Application/
COPY src/FastAndFurious.Infrastructure/FastAndFurious.Infrastructure.csproj src/FastAndFurious.Infrastructure/
COPY src/FastAndFurious.Api/FastAndFurious.Api.csproj src/FastAndFurious.Api/
RUN dotnet restore src/FastAndFurious.Api/FastAndFurious.Api.csproj
COPY src/ src/
RUN dotnet publish src/FastAndFurious.Api/FastAndFurious.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
RUN apt-get update \
    && apt-get install -y --no-install-recommends wget \
    && rm -rf /var/lib/apt/lists/* \
    && groupadd --system --gid 1001 appgroup \
    && useradd --system --uid 1001 --gid appgroup --no-create-home appuser
COPY --from=build --chown=1001:1001 /app/publish .
RUN mkdir -p /app/auth-logs /app/saga-data && chown -R 1001:1001 /app/auth-logs /app/saga-data
USER 1001:1001
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV SAGA_DATA_PATH=/app/saga-data
ENTRYPOINT ["dotnet", "FastAndFurious.Api.dll"]
