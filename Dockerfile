FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

COPY global.json Directory.Build.props Directory.Packages.props nuget.config ./
COPY src/IbanService.Core/IbanService.Core.csproj src/IbanService.Core/
COPY src/IbanService.Api/IbanService.Api.csproj src/IbanService.Api/
RUN dotnet restore src/IbanService.Api/IbanService.Api.csproj

COPY src/ src/
RUN dotnet publish src/IbanService.Api/IbanService.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID

HEALTHCHECK --interval=30s --timeout=3s --start-period=10s \
    CMD curl -fsS http://localhost:8080/healthz || exit 1

ENTRYPOINT ["dotnet", "IbanService.Api.dll"]
