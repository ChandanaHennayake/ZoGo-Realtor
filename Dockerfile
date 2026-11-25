# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project files first for NuGet restore caching
COPY src/zogo.API/zogo.API.csproj src/zogo.API/
COPY src/zogo.Application/zogo.Application.csproj src/zogo.Application/
COPY src/zogo.Domain/zogo.Domain.csproj src/zogo.Domain/
COPY src/zogo.Infrastructure/zogo.Infrastructure.csproj src/zogo.Infrastructure/

RUN dotnet restore src/zogo.API/zogo.API.csproj

# Copy source code and publish Release build
COPY src/ src/
RUN dotnet publish src/zogo.API/zogo.API.csproj -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_HTTP_PORTS=8080
ENV DOTNET_EnableDiagnostics=0

COPY --from=build /app/publish .

EXPOSE 8080

ENTRYPOINT ["dotnet", "zogo.API.dll"]
