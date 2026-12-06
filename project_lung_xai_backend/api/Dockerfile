# Etapa de compilación
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copiar primero solo los .csproj para cachear el restore
COPY project_lung_xai_backend.sln .
COPY 1.PresentationLayer/1.PresentationLayer.csproj 1.PresentationLayer/
COPY 2.BusinessLayer/2.BusinessLayer.csproj 2.BusinessLayer/
COPY 3.DataLayer/3.DataLayer.csproj 3.DataLayer/
COPY 4.Common/4.Common.csproj 4.Common/
RUN dotnet restore 1.PresentationLayer/1.PresentationLayer.csproj

# Copiar el resto del código y publicar
COPY . .
RUN dotnet publish 1.PresentationLayer/1.PresentationLayer.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# Etapa de ejecución
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "1.PresentationLayer.dll"]
