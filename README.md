# hexagonal-orders-api

API de pedidos em .NET 10 que mostra arquitetura hexagonal (portas e adaptadores) e DDD tático num domínio pequeno.

Projeto de estudo pessoal, com dados sintéticos.

## Problema

Em muitas APIs a regra de negócio fica espalhada entre controller, service e ORM. Testar uma regra exige banco, e trocar a infraestrutura mexe no código de negócio. Este projeto mostra o caminho contrário: um domínio que não conhece framework, casos de uso que falam com o mundo só por portas, e adaptadores escolhidos por configuração. O exemplo é um pedido com itens, dinheiro em centavos, máquina de estados, pagamento idempotente e concorrência otimista.

## Arquitetura

```mermaid
flowchart LR
    api["Orders.Api<br/>adaptador de entrada<br/>minimal API, ProblemDetails, OpenAPI"]
    subgraph nucleo["Núcleo"]
        app["Orders.Application<br/>casos de uso"]
        ports{{"Portas<br/>IOrderRepository, IPaymentGateway<br/>IClock, IEventPublisher"}}
        domain["Orders.Domain<br/>agregado Pedido"]
    end
    subgraph saida["Adaptadores de saída"]
        mem["Persistence.InMemory<br/>padrão"]
        pg["Persistence.Postgres<br/>EF Core e Npgsql"]
        pay["Payments.Fake<br/>gateway simulado"]
    end
    api -->|"chama"| app
    app -->|"usa"| domain
    app -->|"depende de"| ports
    mem & pg & pay -.->|"implementa"| ports
```

As dependências apontam para dentro. `Orders.Domain` não referencia nenhum pacote. `Orders.Application` referencia só o domínio. `Orders.Api` é a raiz de composição: o único projeto que conhece todos os adaptadores. Testes de arquitetura garantem essas regras a cada build. Relógio e publicador de eventos têm adaptadores simples no próprio projeto da API. Ciclo de vida do pedido:

```mermaid
stateDiagram-v2
    state "Rascunho (Draft)" as Draft
    state "Confirmado (Confirmed)" as Confirmed
    state "Pago (Paid)" as Paid
    state "Enviado (Shipped)" as Shipped
    state "Cancelado (Cancelled)" as Cancelled
    [*] --> Draft
    Draft --> Confirmed: confirmar, com ao menos 1 item
    Draft --> Cancelled: cancelar
    Confirmed --> Paid: pagar
    Confirmed --> Cancelled: cancelar
    Paid --> Shipped: enviar
    Paid --> Cancelled: cancelar
    Shipped --> [*]
    Cancelled --> [*]
```

Invariantes do agregado: itens só mudam em rascunho; no máximo 10 itens diferentes; quantidade de 1 a 99; pedido sem itens não confirma; o valor pago precisa ser igual ao total; cancelamento só antes do envio. Confirmar, pagar e cancelar geram eventos de domínio, publicados depois da gravação.

## Como rodar

**Em memória (padrão, só o SDK do .NET 10, sem Docker e sem chaves):**

```bash
dotnet run --project src/Orders.Api
```

A API sobe em `http://localhost:5080`, com o documento OpenAPI em `/openapi/v1.json` e o health check em `/health`.

```bash
curl -i -X POST localhost:5080/orders -H "Content-Type: application/json" -d '{"customerId":"11111111-2222-4333-8444-555555555555"}'
curl -X POST localhost:5080/orders/{id}/items -H "Content-Type: application/json" -d '{"sku":"CANECA-300","description":"Caneca 300 ml","unitPriceCents":4590,"quantity":2}'
curl -X POST localhost:5080/orders/{id}/confirm
curl -X POST localhost:5080/orders/{id}/payment -H "Idempotency-Key: pagamento-001"
```

**Com PostgreSQL (Docker):**

```bash
docker compose up --build
```

O compose sobe o PostgreSQL e a API em `http://localhost:8080`, já com `Persistence__Provider=Postgres` e as migrations aplicadas na subida. A senha do banco é um valor óbvio de desenvolvimento, definido só no `docker-compose.yml`. Para trocar, copie `.env.example` para `.env`.

Para rodar a API fora do Docker contra o banco do compose, use `docker compose up -d postgres` e defina as variáveis `Persistence__Provider=Postgres`, `Persistence__ApplyMigrationsOnStartup=true` e `ConnectionStrings__Orders` com host `localhost` e a senha do compose. As migrations ficam em `src/Orders.Adapters.Persistence.Postgres/Migrations`; para criar outra, rode `dotnet tool restore` e `dotnet ef migrations add NomeDaMudanca --project src/Orders.Adapters.Persistence.Postgres`.

## Endpoints

| Método | Rota | O que faz | Respostas |
|---|---|---|---|
| POST | `/orders` | Cria um pedido em rascunho | 201, 400, 422 |
| GET | `/orders/{id}` | Consulta o pedido | 200, 404 |
| POST | `/orders/{id}/items` | Adiciona item ou soma a quantidade do mesmo SKU | 200, 400, 404, 409, 422 |
| POST | `/orders/{id}/confirm` | Confirma o pedido | 200, 404, 409, 422 |
| POST | `/orders/{id}/payment` | Paga pelo gateway; exige o cabeçalho `Idempotency-Key` | 200, 400, 402, 404, 409, 422 |
| POST | `/orders/{id}/ship` | Marca como enviado | 200, 404, 409 |
| POST | `/orders/{id}/cancel` | Cancela com motivo | 200, 400, 404, 409 |
| GET | `/health` | Health check (inclui o banco quando é PostgreSQL) | 200, 503 |

Erros seguem a RFC 9457 (`application/problem+json`) com a extensão `code`, por exemplo `order.empty` ou `order.invalid_transition`. Códigos: 400 entrada inválida, 402 pagamento recusado, 404 pedido não encontrado, 409 transição inválida ou conflito de versão, 422 regra de negócio violada. Repetir o pagamento com a mesma chave devolve o mesmo resultado sem cobrar de novo. O gateway simulado recusa valores acima de R$ 5.000,00, o que permite testar a recusa.

## Decisões

- [ADR 0001: arquitetura hexagonal em vez de camadas](docs/adr/0001-arquitetura-hexagonal.md). Porque deixa o domínio livre de framework, torna a troca de adaptador uma questão de configuração e permite verificar a regra de dependência em teste.
- [ADR 0002: dinheiro em centavos](docs/adr/0002-dinheiro-em-centavos.md). Porque soma de inteiros é exata e não existe fração de centavo em nenhuma camada.
- [ADR 0003: concorrência otimista](docs/adr/0003-concorrencia-otimista.md). Porque conflito é raro: detectar pela versão custa menos que travar linha e impede sobrescrita silenciosa.
- [ADR 0004: adaptadores em memória como padrão](docs/adr/0004-adaptadores-em-memoria-por-padrao.md). Porque qualquer pessoa consegue rodar e testar só com o SDK, sem Docker nem chave.
- Sem mediador nem mapeador automático. Porque cada caso de uso é uma classe com um método e o mapeamento explícito cabe em poucas linhas.

## Testes

```bash
dotnet test
```

| Projeto | O que cobre |
|---|---|
| `Orders.Domain.Tests` | Objetos de valor, a matriz completa de transições e as invariantes |
| `Orders.Application.Tests` | Casos de uso com adaptadores em memória: idempotência, falha entre cobrar e gravar, recusa, conflito de versão |
| `Orders.Api.Tests` | HTTP de ponta a ponta com `WebApplicationFactory`: status, ProblemDetails, validação, OpenAPI, health |
| `Orders.Architecture.Tests` | Regras de dependência com NetArchTest |
| `Orders.Adapters.Persistence.Postgres.Tests` | Repositório e API sobre PostgreSQL real com Testcontainers |

Sem Docker, os testes de PostgreSQL aparecem como pulados, com o motivo. No CI a variável `ORDERS_REQUIRE_DOCKER=true` faz esses testes falharem em vez de pular. Os testes usam xUnit v3 no Microsoft Testing Platform (configurado em `global.json`). O CI (`.github/workflows/ci.yml`) compila, roda todos os testes, constrói a imagem Docker sem publicar e faz varredura de segredos com gitleaks.

## Limitações e próximos passos

- Eventos são publicados depois da gravação, sem outbox. Se o processo cair entre as duas etapas, o evento se perde. Próximo passo: outbox na mesma transação.
- Cancelar um pedido pago não estorna. O evento `OrderCancelled` informa o status anterior para um consumidor tratar o estorno.
- A concorrência otimista cobre a janela da própria requisição. Falta expor `ETag` e aceitar `If-Match`.
- O gateway de pagamento é simulado e guarda as chaves de idempotência em memória.
- Migrations na subida servem para uso local. Em produção, devem rodar como etapa separada do deploy.
- Não há autenticação, listagem nem paginação de pedidos, e só existe uma moeda (BRL).

## Licença

[MIT](LICENSE).
