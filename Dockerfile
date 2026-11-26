# syntax=docker/dockerfile:1

# ---- Build: publish the Blazor WebAssembly app to static files ----
# The output is plain HTML/JS/.wasm that runs on any CPU, so always build on the
# builder's own platform (no slow emulation when targeting another architecture).
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first so this layer is cached until the project file changes.
COPY GeoBoard.csproj ./
RUN dotnet restore

COPY . .
RUN dotnet publish GeoBoard.csproj -c Release -o /app/publish --no-restore

# ---- Run: serve the static files with nginx ----
FROM nginx:1.27-alpine AS final
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/publish/wwwroot /usr/share/nginx/html

EXPOSE 80
