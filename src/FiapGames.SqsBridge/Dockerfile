# Base images are pinned by digest so a build is reproducible; Dependabot (docker ecosystem) proposes the bumps.
FROM mcr.microsoft.com/dotnet/sdk:10.0@sha256:046c6df62a10abcd536338aeefa0aba0faa63d028f35250e50ef62feb2a034db AS build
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

FROM mcr.microsoft.com/dotnet/aspnet:11.0@sha256:529e320c926237e4e65460db697c580d8f83c0c573bb340e6846a7e8d46cb8bf AS runtime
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
