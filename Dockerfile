# EFG Events, the web app. docker-compose.yml runs it together with SQL Server.

# Build. The project files go in first, so the packages stay cached until one of them changes.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/Ems.Domain/Ems.Domain.csproj src/Ems.Domain/
COPY src/Ems.Application/Ems.Application.csproj src/Ems.Application/
COPY src/Ems.Infrastructure/Ems.Infrastructure.csproj src/Ems.Infrastructure/
COPY src/Ems.Web.Ui/Ems.Web.Ui.csproj src/Ems.Web.Ui/
COPY src/Ems.Web/Ems.Web.csproj src/Ems.Web/
RUN dotnet restore src/Ems.Web/Ems.Web.csproj
COPY src/ src/
# Publish restores again on purpose: the SDK only adds the package with Blazor's own scripts (blazor.web.js) once it
# can see .razor files, and the restore above ran before they were copied in.
RUN dotnet publish src/Ems.Web/Ems.Web.csproj --configuration Release --output /app

# Run. Just the ASP.NET Core runtime, as a user without root rights.
FROM mcr.microsoft.com/dotnet/aspnet:10.0
RUN apt-get update \
    && apt-get install --yes --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/* \
    && mkdir -p /home/app/.aspnet/DataProtection-Keys /data/ssis-inbox /data/ssis-participants \
    && chown -R app:app /home/app/.aspnet /data/ssis-inbox /data/ssis-participants \
    && printf '#!/bin/sh\nexec dotnet /app/Ems.Web.dll demo "$@"\n' > /usr/local/bin/ems-demo \
    && chmod 755 /usr/local/bin/ems-demo
WORKDIR /app
COPY --from=build /app .
USER app

# The keys that protect form tokens live here. Compose mounts a volume, so a restart doesn't invalidate open pages.
VOLUME /home/app/.aspnet/DataProtection-Keys
EXPOSE 8080
HEALTHCHECK --interval=10s --timeout=5s --start-period=30s --retries=6 CMD curl --fail --silent http://localhost:8080/health || exit 1
ENTRYPOINT ["dotnet", "Ems.Web.dll"]
