# Etapa 1: Build con SDK
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copia los archivos .csproj para aprovechar la caché de restauración
COPY ["RestoAdmin.API/RestoAdmin.API.csproj", "RestoAdmin.API/"]
COPY ["RestoAdmin.Application/RestoAdmin.Application.csproj", "RestoAdmin.Application/"]
COPY ["RestoAdmin.Domain/RestoAdmin.Domain.csproj", "RestoAdmin.Domain/"]
COPY ["RestoAdmin.Infrastructure/RestoAdmin.Infrastructure.csproj", "RestoAdmin.Infrastructure/"]

# Restaura dependencias usando el proyecto principal
RUN dotnet restore "RestoAdmin.API/RestoAdmin.API.csproj"

# Copia el resto del código fuente (todo el repositorio)
COPY . .

# Publica el proyecto API en modo Release
WORKDIR "/src/RestoAdmin.API"
RUN dotnet publish "RestoAdmin.API.csproj" -c Release -o /app/publish

# Etapa 2: Imagen final de runtime (más ligera)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
EXPOSE 8080

# Copia los binarios ya compilados desde la etapa anterior
COPY --from=build /app/publish .

# Variables de entorno recomendadas para que escuche en el puerto 8080
ENV ASPNETCORE_URLS=http://+:8080

ENTRYPOINT ["dotnet", "RestoAdmin.API.dll"]