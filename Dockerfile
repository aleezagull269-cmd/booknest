# Stage 1: Build & Publish
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json ./
COPY src/BookNest.Web/BookNest.Web.csproj src/BookNest.Web/
RUN dotnet restore src/BookNest.Web/BookNest.Web.csproj

COPY src/BookNest.Web/ src/BookNest.Web/
RUN dotnet publish src/BookNest.Web/BookNest.Web.csproj -c Release -o /app/publish --no-restore

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Create non-root user and persistent directories for uploads and data protection keys
RUN useradd --create-home --shell /bin/bash appuser \
    && mkdir -p /app/uploads /app/keys \
    && chown -R appuser:appuser /app

COPY --from=build --chown=appuser:appuser /app/publish .

USER appuser

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "BookNest.Web.dll"]
