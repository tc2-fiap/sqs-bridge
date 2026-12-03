# Base images are pinned by digest so a build is reproducible; Dependabot (docker ecosystem) proposes the bumps.
FROM mcr.microsoft.com/dotnet/sdk:10.0@sha256:cf3f65c82e25016f002204a1940137934f5a368b4fa7084b6b744b08a4832eff AS build
WORKDIR /src

# git is needed only to bake this image's own commit SHA into build-info.json
# (same mechanism as every other service). Tolerates a missing .git/commit so a
# local `docker build` of a not-yet-committed checkout still works.
RUN apt-get update && apt-get install -y --no-install-recommends git && rm -rf /var/lib/apt/lists/*

COPY src/FiapGames.SqsBridge/FiapGames.SqsBridge.csproj src/FiapGames.SqsBridge/
RUN dotnet restore src/FiapGames.SqsBridge/FiapGames.SqsBridge.csproj

COPY . .
RUN echo "{\"sha\":\"$(git rev-parse HEAD 2>/dev/null || echo unknown)\",\"buildTime\":\"$(date -u +%Y-%m-%dT%H:%M:%SZ)\"}" > /build-info.json

RUN dotnet publish src/FiapGames.SqsBridge/FiapGames.SqsBridge.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0@sha256:446dbac5f41166b69462c29c109999b5bfc893993c4fe112cfe4a25e953272c5 AS runtime
WORKDIR /app

# Pick up the OS security fixes published since the base image was built (a scan found fixed HIGH advisories in
# packages such as apt that the pinned base still carried). Runs as root, before dropping privileges below.
RUN apt-get update && apt-get upgrade -y --no-install-recommends && rm -rf /var/lib/apt/lists/*

# Numeric UID (the "app" user of the .NET images, 1654): the cluster's runAsNonRoot check can verify a number.
USER 1654

COPY --from=build /app/publish .
COPY --from=build /build-info.json .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "FiapGames.SqsBridge.dll"]
