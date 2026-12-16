# Stage 1: Build & Publish
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copiar proyectos para optimizar el caché de capas en dotnet restore
COPY ["src/Adapters/TiendaRepuestos.Api/TiendaRepuestos.Api.csproj", "src/Adapters/TiendaRepuestos.Api/"]
COPY ["src/Core/TiendaRepuestos.Application/TiendaRepuestos.Application.csproj", "src/Core/TiendaRepuestos.Application/"]
COPY ["src/Core/TiendaRepuestos.Domain/TiendaRepuestos.Domain.csproj", "src/Core/TiendaRepuestos.Domain/"]
COPY ["src/Infrastructure/TiendaRepuestos.Infrastructure/TiendaRepuestos.Infrastructure.csproj", "src/Infrastructure/TiendaRepuestos.Infrastructure/"]

RUN dotnet restore "src/Adapters/TiendaRepuestos.Api/TiendaRepuestos.Api.csproj"

# Copiar código fuente y publicar en Release
COPY src/ src/
RUN dotnet publish "src/Adapters/TiendaRepuestos.Api/TiendaRepuestos.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "TiendaRepuestos.Api.dll"]
