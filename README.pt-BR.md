[English](README.en-US.md) · **Português**

# FIAP Games — SQS Bridge

Um worker pequeno, sempre ligado, que encaminha dois eventos do RabbitMQ — `UserCreatedEvent` e `PaymentProcessedEvent` — para uma fila AWS SQS, de onde a [`notifications-function`](https://github.com/tc2-fiap/notifications-function) (uma Lambda) os recolhe. Ele existe porque uma Lambda na nuvem não consegue consumir do RabbitMQ que roda dentro do cluster local, e expor o broker à internet era a pior troca. Sem regra de negócio, sem estado, sem banco.

```
users-api / payments-api ──▶ RabbitMQ ──▶ sqs-bridge ──▶ SQS ──▶ notifications-function
                                          (este repo)
```

- Filas próprias, `sqs-bridge-user-created` e `sqs-bridge-payment-processed`, para receber a sua própria cópia de cada evento ao lado dos demais assinantes.
- Se o SQS estiver inacessível, a exceção se propaga: o MassTransit tenta de novo com backoff exponencial (5 vezes) e depois estaciona a mensagem na fila `_error` — nada é descartado em silêncio. Um evento reentregue é inofensivo, pois a função deduplica pelas próprias chaves.
- O corpo no SQS é `{"type":"…Event","payload":{…}}`, camelCase, enums como texto. Esse corpo é um contrato com a função, fixado por testes dos dois lados.
- Falha na partida sem `Sqs:QueueUrl`. As credenciais AWS vêm das variáveis padrão `AWS_ACCESS_KEY_ID` / `AWS_SECRET_ACCESS_KEY` (um Secret do Kubernetes); o usuário IAM por trás delas só pode fazer `sqs:SendMessage` naquela fila.

## Rodar como parte do sistema

Implantado pelo chart Helm [`orchestration`](https://github.com/tc2-fiap/orchestration), que precisa da URL da fila e da chave AWS — veja o README dele. Nada aqui roda sozinho sem uma fila.

## Testar

```bash
./scripts/test.sh           # só Docker; os testes de SQS são pulados
LIVE=1 ./scripts/test.sh    # + os testes de SQS contra o ElasticMQ (emulador compatível com SQS)
```

## Documentação

Arquitetura e registro de decisões: [`github.com/tc2-fiap/documentation`](https://github.com/tc2-fiap/documentation), entrada do `notes.md` sobre a migração serverless.
