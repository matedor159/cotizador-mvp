FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY Cotizador.Api.csproj .
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
RUN mkdir -p /llaves && chown app:app /llaves
ENV ASPNETCORE_HTTP_PORTS=8080 \
    DataProtection__Ruta=/llaves
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Cotizador.Api.dll"]
