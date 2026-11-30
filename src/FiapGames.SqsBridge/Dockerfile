FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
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

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

USER app

COPY --from=build /app/publish .
COPY --from=build /build-info.json .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "FiapGames.SqsBridge.dll"]
