# Build stage: restore first (cached while project files do not change), then publish.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props ./
COPY src/Orders.Domain/Orders.Domain.csproj src/Orders.Domain/
COPY src/Orders.Application/Orders.Application.csproj src/Orders.Application/
COPY src/Orders.Adapters.Persistence.InMemory/Orders.Adapters.Persistence.InMemory.csproj src/Orders.Adapters.Persistence.InMemory/
COPY src/Orders.Adapters.Persistence.Postgres/Orders.Adapters.Persistence.Postgres.csproj src/Orders.Adapters.Persistence.Postgres/
COPY src/Orders.Adapters.Payments.Fake/Orders.Adapters.Payments.Fake.csproj src/Orders.Adapters.Payments.Fake/
COPY src/Orders.Api/Orders.Api.csproj src/Orders.Api/
RUN dotnet restore src/Orders.Api/Orders.Api.csproj

COPY src/ src/
RUN dotnet publish src/Orders.Api/Orders.Api.csproj --configuration Release --output /app --no-restore

# Runtime stage: ASP.NET Core runtime only, running as the non-root user that ships with the image.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app ./

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID

ENTRYPOINT ["dotnet", "Orders.Api.dll"]
