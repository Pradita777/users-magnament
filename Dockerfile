# syntax=docker/dockerfile:1

# ---------- Etapa 1: compilar y publicar ----------
# Se usa el SDK (pesado, ~800 MB) solo para construir. No llega a la imagen final.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Se copia primero el .csproj y se restaura: mientras no cambien las dependencias,
# Docker reutiliza esta capa cacheada y no vuelve a bajar los paquetes NuGet.
COPY src/User.Api.Core/User.Api.Core.csproj src/User.Api.Core/
RUN dotnet restore src/User.Api.Core/User.Api.Core.csproj

# Ahora sí el resto del código.
COPY . .
RUN dotnet publish src/User.Api.Core/User.Api.Core.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# ---------- Etapa 2: imagen final ----------
# Solo el runtime de ASP.NET (~110 MB): ni compilador, ni código fuente.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Kestrel escucha en 8080. Se evita el 80 porque el usuario no-root no puede
# abrir puertos por debajo de 1024.
ENV ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    Storage__Provider=File \
    Storage__Path=/app/data/users

# Carpeta de persistencia de FileDatabase, propiedad del usuario que ejecuta la app.
# Móntala como volumen o los usuarios se pierden al recrear el contenedor.
RUN mkdir -p /app/data/users && chown -R $APP_UID:$APP_UID /app/data
VOLUME ["/app/data/users"]

COPY --from=build /app/publish .

# Imagen no-root: si un atacante escapa de la app, no es root en el contenedor.
USER $APP_UID

EXPOSE 8080
ENTRYPOINT ["dotnet", "User.Api.Core.dll"]
