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

## Run as part of the system

Deployed by the [`orchestration`](https://github.com/tc2-fiap/orchestration) Helm chart, which needs the queue URL and the AWS key — see its README. Nothing here runs standalone without a queue.

## Test

```bash
./scripts/test.sh           # Docker only; the SQS tests are skipped
LIVE=1 ./scripts/test.sh    # + the SQS tests against ElasticMQ (an SQS-compatible emulator)
```

## Documentation

Architecture and the decision record: [`github.com/tc2-fiap/documentation`](https://github.com/tc2-fiap/documentation), `notes.md` entry on the serverless migration.
