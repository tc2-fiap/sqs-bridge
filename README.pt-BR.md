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

## Configuração

Tudo são variáveis de ambiente (forma `__` do ASP.NET Core). A mesma imagem roda contra a SQS local ou a AWS real; só estas mudam.

| Variável | Obrigatória | Significado |
|---|---|---|
| `Sqs__QueueUrl` | sim | URL da fila de destino (a aplicação não sobe sem ela) |
| `Sqs__ServiceUrl` | não | substitui o endpoint da SQS. **Defina para o ElasticMQ**, por exemplo `http://elasticmq:9324`; deixe vazia na AWS. Quando definida, usa credenciais fixas de mentira |
| `Sqs__Region` | não | região da AWS (`us-east-1` se ausente; o chart e o Compose passam `us-east-2`) |
| `AWS_ACCESS_KEY_ID` / `AWS_SECRET_ACCESS_KEY` | só na AWS | o usuário IAM que pode fazer `sqs:SendMessage` nessa fila |
| `RabbitMq__Host`, `RabbitMq__VirtualHost`, `RabbitMq__Username`, `RabbitMq__Password` | | o broker de onde ele consome |

| Destino | `Sqs__QueueUrl` | `Sqs__ServiceUrl` |
|---|---|---|
| Local (ElasticMQ) | `http://elasticmq:9324/000000000000/fiap-notifications` | `http://elasticmq:9324` |
| AWS | a saída `QueueUrl` da stack da `notifications-function` | vazia |

## Rodar como parte do sistema

Implantado pelo chart Helm [`orchestration`](https://github.com/tc2-fiap/orchestration) quando `global.notifications.processor` é `lambda` ou `both`. Com `global.aws.local.enabled=true` o chart deriva as duas URLs acima do nome da fila local; caso contrário usa `global.aws.queueUrl` e a chave AWS de `aws.bridge.*`. Docker Compose: `make local-aws` (local) ou `docker compose --profile aws up -d` (AWS), em `orchestration/compose`. Nada aqui roda sozinho sem uma fila.

## Testar

```bash
./scripts/test.sh           # todos os testes, com cobertura; só Docker (o ElasticMQ, um emulador compatível com SQS, sobe sozinho, por Testcontainers)
```

## Documentação

Arquitetura e registro de decisões: [`github.com/tc2-fiap/documentation`](https://github.com/tc2-fiap/documentation), entrada do `notes.md` sobre a migração serverless.
