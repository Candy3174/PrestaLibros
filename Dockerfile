# Para Render. Va en la raiz del repo y solo publica la API
# (la app MAUI no se puede compilar en esta imagen).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish PrestaLibrosAPI/PrestaLibrosAPI.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .
# Render manda el trafico al puerto 10000. El puerto va fijo aqui:
# un ${PORT} se resolveria al construir la imagen, no al arrancar.
ENV ASPNETCORE_URLS=http://+:10000
EXPOSE 10000
ENTRYPOINT ["dotnet", "PrestaLibrosAPI.dll"]
