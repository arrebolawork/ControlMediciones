# ==========================================
# ETAPA 1: COMPILACIÓN
# ==========================================
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copiar primero los proyectos para aprovechar la caché de Docker.
COPY Backend/ControlMediciones.Domain/ControlMediciones.Domain.csproj Backend/ControlMediciones.Domain/
COPY Backend/ControlMediciones.Application/ControlMediciones.Application.csproj Backend/ControlMediciones.Application/
COPY Backend/ControlMediciones.Persistence/ControlMediciones.Persistence.csproj Backend/ControlMediciones.Persistence/
COPY Backend/ControlMediciones.Server/ControlMediciones.Server.csproj Backend/ControlMediciones.Server/

RUN dotnet restore Backend/ControlMediciones.Server/ControlMediciones.Server.csproj

# Copiar el código fuente de los cuatro proyectos.
COPY Backend/ Backend/

RUN dotnet publish Backend/ControlMediciones.Server/ControlMediciones.Server.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

# ==========================================
# ETAPA 2: EJECUCIÓN
# ==========================================
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=10000
EXPOSE 10000

COPY --from=build /app/publish .

USER $APP_UID

ENTRYPOINT ["dotnet", "ControlMediciones.Server.dll"]
