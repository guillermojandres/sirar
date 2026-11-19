FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# restore
COPY SIRAR.slnx ./
COPY src/SIRAR.Core/SIRAR.Core.csproj src/SIRAR.Core/
COPY src/SIRAR.Infrastructure/SIRAR.Infrastructure.csproj src/SIRAR.Infrastructure/
COPY src/SIRAR.Web/SIRAR.Web.csproj src/SIRAR.Web/
RUN dotnet restore src/SIRAR.Web/SIRAR.Web.csproj

# publish
COPY src/ src/
RUN dotnet publish src/SIRAR.Web/SIRAR.Web.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    TZ=America/El_Salvador \
    Etl__CsvPath=/app/data/notas_historicas.csv
COPY --from=build /app/publish .
COPY data/ /app/data/
# writable key ring for the non-root user
RUN mkdir -p /home/app/.aspnet/DataProtection-Keys && chown -R $APP_UID /home/app/.aspnet
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "SIRAR.Web.dll"]
