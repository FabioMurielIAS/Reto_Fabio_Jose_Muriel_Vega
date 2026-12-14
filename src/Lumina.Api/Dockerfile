# Build multi-stage: el SDK solo existe en la etapa de compilación; la imagen final lleva solo el runtime de ASP.NET.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# 1) Restaurar con solo los archivos de proyecto, para aprovechar la caché de capas.
COPY Directory.Build.props Directory.Packages.props nuget.config ./
COPY src/Lumina.Api/Lumina.Api.csproj src/Lumina.Api/
COPY src/Lumina.Compartido/Lumina.Compartido.csproj src/Lumina.Compartido/
COPY src/Modulos/Lumina.Puntos/Lumina.Puntos.csproj src/Modulos/Lumina.Puntos/
COPY src/Modulos/Lumina.Redenciones/Lumina.Redenciones.csproj src/Modulos/Lumina.Redenciones/
RUN dotnet restore src/Lumina.Api/Lumina.Api.csproj

# 2) Compilar y publicar.
COPY src/ src/
RUN dotnet publish src/Lumina.Api/Lumina.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .
# Usuario sin privilegios que ya trae la imagen oficial.
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Lumina.Api.dll"]
