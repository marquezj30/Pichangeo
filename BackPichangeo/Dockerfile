# Consulte https://aka.ms/customizecontainer para aprender a personalizar su contenedor de depuración y cómo Visual Studio usa este Dockerfile para compilar sus imágenes para una depuración más rápida.

# Esta fase se usa cuando se ejecuta desde VS en modo rápido (valor predeterminado para la configuración de depuración)
#FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
#USER $APP_UID
#WORKDIR /app
#EXPOSE 8080
#EXPOSE 8081


# Esta fase se usa para compilar el proyecto de servicio
#FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
#ARG BUILD_CONFIGURATION=Release
#WORKDIR /src
#COPY ["BackPichangeo/BackPichangeo.csproj", "BackPichangeo/"]
#RUN dotnet restore "./BackPichangeo/BackPichangeo.csproj"
#COPY . .
#WORKDIR "/src/BackPichangeo"
#RUN dotnet build "./BackPichangeo.csproj" -c $BUILD_CONFIGURATION -o /app/build

# Esta fase se usa para publicar el proyecto de servicio que se copiará en la fase final.
#FROM build AS publish
#ARG BUILD_CONFIGURATION=Release
#RUN dotnet publish "./BackPichangeo.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# Esta fase se usa en producción o cuando se ejecuta desde VS en modo normal (valor predeterminado cuando no se usa la configuración de depuración)
#FROM base AS final
#WORKDIR /app
#COPY --from=publish /app/publish .
#ENTRYPOINT ["dotnet", "BackPichangeo.dll"]




#PRUEBA RENZO#######################################################

# ─────────────────────────────────────────────
# ETAPA 1: Compilar el proyecto
# ─────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copiar el .csproj y restaurar dependencias primero (mejor uso de cache de Docker)
COPY ["BackPichangeo.csproj", "."]
RUN dotnet restore "BackPichangeo.csproj"

# Copiar todo el código fuente y compilar
COPY . .
RUN dotnet publish "BackPichangeo.csproj" -c Release -o /app/publish /p:UseAppHost=false

# ─────────────────────────────────────────────
# ETAPA 2: Imagen final (liviana, sin SDK)
# ─────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Copiar los archivos publicados desde la etapa anterior
COPY --from=build /app/publish .

# Forzar HTTP en el puerto 8080 (sin certificado SSL en el contenedor)
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

EXPOSE 8080

ENTRYPOINT ["dotnet", "BackPichangeo.dll"]