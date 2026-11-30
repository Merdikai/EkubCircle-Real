# Multi-stage Dockerfile for EkubCircle .NET 10 Web API
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution and project definitions for optimized caching
COPY backend/EkubCircle.sln ./backend/
COPY backend/src/EkubCircle.Domain/EkubCircle.Domain.csproj ./backend/src/EkubCircle.Domain/
COPY backend/src/EkubCircle.Application/EkubCircle.Application.csproj ./backend/src/EkubCircle.Application/
COPY backend/src/EkubCircle.Infrastructure/EkubCircle.Infrastructure.csproj ./backend/src/EkubCircle.Infrastructure/
COPY backend/src/EkubCircle.API/EkubCircle.API.csproj ./backend/src/EkubCircle.API/
COPY backend/tests/EkubCircle.Tests/EkubCircle.Tests.csproj ./backend/tests/EkubCircle.Tests/

RUN dotnet restore backend/EkubCircle.sln

# Copy the entire source tree
COPY backend/ ./backend/

# Build and publish
WORKDIR /src/backend/src/EkubCircle.API
RUN dotnet publish -c Release -o /app/publish --no-restore

# Final runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 5000

ENV ASPNETCORE_URLS=http://+:5000
ENV ASPNETCORE_ENVIRONMENT=Production

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "EkubCircle.API.dll"]
