**English** · [Português](README.pt-BR.md)

# FIAP Games — SQS Bridge

A tiny always-on worker that forwards two RabbitMQ events — `UserCreatedEvent` and `PaymentProcessedEvent` — to an AWS SQS queue, where [`notifications-function`](https://github.com/tc2-fiap/notifications-function) (a Lambda) picks them up. It exists because a Lambda in the cloud cannot consume from the RabbitMQ inside the local cluster, and exposing the broker to the internet was the worse trade. No business logic, no state, no database.

```
users-api / payments-api ──▶ RabbitMQ ──▶ sqs-bridge ──▶ SQS ──▶ notifications-function
                                          (this repo)
```

- Own queues, `sqs-bridge-user-created` and `sqs-bridge-payment-processed`, so it gets its own copy of each event next to every other subscriber.
- If SQS is unreachable the exception propagates: MassTransit retries with exponential backoff (5 times), then parks the message in the `_error` queue — nothing is silently dropped. A redelivered event is harmless, since the function deduplicates on its own keys.
- The SQS body is `{"type":"…Event","payload":{…}}`, camelCase, enums as strings. That body is a contract with the function, pinned by tests on both sides.
- Fails at boot without `Sqs:QueueUrl`. AWS credentials come from the standard `AWS_ACCESS_KEY_ID` / `AWS_SECRET_ACCESS_KEY` variables (a Kubernetes Secret); the IAM user behind them can only `sqs:SendMessage` to that one queue.

## Configuration

All settings are environment variables (ASP.NET Core `__` form). The same image runs against local SQS or real AWS; only these change.

| Variable | Required | Meaning |
|---|---|---|
| `Sqs__QueueUrl` | yes | URL of the queue to send to (the app refuses to start without it) |
| `Sqs__ServiceUrl` | no | SQS endpoint override. **Set it for ElasticMQ**, e.g. `http://elasticmq:9324`; leave it empty for AWS. When set, fixed placeholder credentials are used |
| `Sqs__Region` | no | AWS region (`us-east-1` if unset; the chart and Compose pass `us-east-2`) |
| `AWS_ACCESS_KEY_ID` / `AWS_SECRET_ACCESS_KEY` | AWS only | the IAM user that may `sqs:SendMessage` to that queue |
| `RabbitMq__Host`, `RabbitMq__VirtualHost`, `RabbitMq__Username`, `RabbitMq__Password` | | the broker it consumes from |

| Target | `Sqs__QueueUrl` | `Sqs__ServiceUrl` |
|---|---|---|
| Local (ElasticMQ) | `http://elasticmq:9324/000000000000/fiap-notifications` | `http://elasticmq:9324` |
| AWS | the `QueueUrl` output of the `notifications-function` stack | empty |

## Run as part of the system

Deployed by the [`orchestration`](https://github.com/tc2-fiap/orchestration) Helm chart when `global.notifications.processor` is `lambda` or `both`. With `global.aws.local.enabled=true` the chart derives the two URLs above from the local queue name; otherwise it takes `global.aws.queueUrl` and the AWS key from `aws.bridge.*`. Docker Compose: `make local-aws` (local) or `docker compose --profile aws up -d` (AWS), in `orchestration/compose`. Nothing here runs standalone without a queue.

## Test

```bash
./scripts/test.sh           # all tests, with coverage; Docker only (ElasticMQ, an SQS-compatible emulator, starts itself through Testcontainers)
```

## Documentation

Architecture and the decision record: [`github.com/tc2-fiap/documentation`](https://github.com/tc2-fiap/documentation), `notes.md` entry on the serverless migration.
