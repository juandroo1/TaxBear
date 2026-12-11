# syntax=docker/dockerfile:1

# Build: SDK-Image, die Version kommt aus global.json (SDK 10.0.400 oder neuer)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_NOLOGO=1
WORKDIR /src

# Zuerst nur die Projektdateien: Der Restore bleibt im Cache, solange sich keine Abhängigkeit ändert.
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/TaxBear.Domain/TaxBear.Domain.csproj src/TaxBear.Domain/
COPY src/TaxBear.Catalog/TaxBear.Catalog.csproj src/TaxBear.Catalog/
COPY src/TaxBear.Data/TaxBear.Data.csproj src/TaxBear.Data/
COPY src/TaxBear.Web.Client/TaxBear.Web.Client.csproj src/TaxBear.Web.Client/
COPY src/TaxBear.Web/TaxBear.Web.csproj src/TaxBear.Web/
RUN dotnet restore src/TaxBear.Web/TaxBear.Web.csproj

COPY src/ src/
# Katalog: Die YAML-Dateien kommen nach /app/catalog, die Schemas bettet TaxBear.Catalog ein.
COPY catalog/ catalog/
# Release mit Trimming des WebAssembly-Clients; Trim-Warnungen gelten wie alle Warnungen als Fehler.
RUN dotnet publish src/TaxBear.Web/TaxBear.Web.csproj --configuration Release --no-restore \
        --output /app -p:UseAppHost=false

# Laufzeit: nur ASP.NET Core, ohne SDK und ohne Zusatzwerkzeuge
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .

# Non-Root-User «app» aus dem Basis-Image; die App lauscht auf Port 8080 (ASPNETCORE_HTTP_PORTS).
USER $APP_UID
EXPOSE 8080

# Der Healthcheck nutzt die App selbst, weil das Image weder curl noch wget enthält.
HEALTHCHECK --interval=30s --timeout=5s --start-period=30s --start-interval=2s --retries=3 \
    CMD ["dotnet", "TaxBear.Web.dll", "healthcheck"]

ENTRYPOINT ["dotnet", "TaxBear.Web.dll"]
