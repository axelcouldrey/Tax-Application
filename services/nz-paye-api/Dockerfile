# Container image for the NZ PAYE API.
#
# Two stages: the "build" stage has the full .NET SDK and compiles the app;
# the final stage has only the runtime and the compiled output. The SDK,
# source code and build tools never reach the image that runs.
#
# Build from this folder:  docker build -t nz-paye-api .

# ---- Build stage -----------------------------------------------------------
# --platform=$BUILDPLATFORM runs the SDK natively (arm64 on a Mac, amd64 in
# CI) instead of emulating another CPU slowly. The output is portable .NET
# code that runs on either CPU, so the target only matters for the runtime
# stage below.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0.404 AS build
WORKDIR /src

# Restore first, using only the files that list dependencies. Docker caches
# this layer, so changing code doesn't re-download every package.
COPY global.json Directory.Build.props ./
COPY src/NzPayeApi/NzPayeApi.csproj src/NzPayeApi/packages.lock.json src/NzPayeApi/
RUN dotnet restore src/NzPayeApi --locked-mode

# Then copy the code and publish a Release build.
COPY src/NzPayeApi/ src/NzPayeApi/
RUN dotnet publish src/NzPayeApi --no-restore --configuration Release --output /app

# ---- Runtime stage ---------------------------------------------------------
# "Chiseled" Ubuntu: only what .NET needs to run. No shell, no package
# manager, and a non-root user by default, so there is far less to attack.
FROM mcr.microsoft.com/dotnet/aspnet:10.0.15-noble-chiseled AS runtime
WORKDIR /app
COPY --from=build /app .

# Run as the image's built-in non-root user (UID 1654), never as root.
USER $APP_UID

# The base image sets ASPNETCORE_HTTP_PORTS=8080, matching ADR 0008.
EXPOSE 8080

# No HEALTHCHECK: there is no shell or curl in this image, and Kubernetes
# uses its own probes (/health/live and /health/ready) instead.
ENTRYPOINT ["dotnet", "NzPayeApi.dll"]
