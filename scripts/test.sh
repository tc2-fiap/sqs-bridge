#!/usr/bin/env bash
# Runs the test suite in a .NET SDK container. With LIVE=1 it also starts ElasticMQ (an
# SQS-compatible emulator) so the SqsQueueSender tests hit a real SQS API instead of being skipped.
set -euo pipefail
cd "$(dirname "$0")/.."

NET=fiap-bridge-test
EXTRA=()
if [ "${LIVE:-0}" = "1" ]; then
  docker rm -f fiap-bridge-sqs >/dev/null 2>&1 || true
  docker network rm "$NET" >/dev/null 2>&1 || true
  docker network create "$NET" >/dev/null
  docker run -d --name fiap-bridge-sqs --network "$NET" softwaremill/elasticmq-native:latest >/dev/null
  trap 'docker rm -f fiap-bridge-sqs >/dev/null 2>&1; docker network rm "$NET" >/dev/null 2>&1' EXIT
  sleep 4
  EXTRA=(--network "$NET" -e SQS_ENDPOINT=http://fiap-bridge-sqs:9324)
fi

docker run --rm "${EXTRA[@]}" \
  --user "$(id -u):$(id -g)" \
  -e HOME=/tmp -e DOTNET_CLI_HOME=/tmp -e DOTNET_NOLOGO=1 \
  -v "$PWD":/src -w /src/tests/FiapGames.SqsBridge.Tests \
  mcr.microsoft.com/dotnet/sdk:10.0 \
  dotnet test --nologo
