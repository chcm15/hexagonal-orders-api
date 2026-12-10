# ADR 0003: Concorrência otimista pela versão do agregado

Status: aceito. Data: 2026-12-10.

## Contexto

Duas requisições podem carregar o mesmo pedido ao mesmo tempo, por exemplo um pagamento e um cancelamento. Sem controle, a segunda gravação apaga a primeira sem aviso (lost update). Conflitos assim são raros, então travar a linha em toda leitura penaliza o caso comum.

## Decisão

- Todo agregado tem `Version`: a versão gravada de onde ele foi lido.
- O repositório só grava se a versão armazenada ainda for essa, e grava com versão + 1.
- No adaptador em memória, a comparação acontece sob um lock.
- No PostgreSQL, a coluna `version` é concurrency token do EF Core: o `UPDATE` leva `WHERE version = <versão lida>`. Se nenhuma linha muda, o EF acusa conflito.
- Conflito vira `ConcurrencyConflictException` na aplicação e HTTP 409 na API. A versão atual aparece em toda resposta.

## Consequências

- Nada fica travado; leituras nunca esperam.
- Conflito é explícito: o cliente recebe 409, consulta de novo e decide.
- A checagem cobre o intervalo entre a leitura e a gravação da mesma requisição. Para detectar que o cliente agiu sobre uma versão antiga que ele mesmo viu, falta expor `ETag` e aceitar `If-Match` (próximo passo).

## Alternativas consideradas

- Lock pessimista (`SELECT ... FOR UPDATE`): segura conexão e transação, e não tem equivalente simples no adaptador em memória.
- Coluna de sistema `xmin` do PostgreSQL como token: funciona, mas amarra o conceito ao banco e não vale para os outros adaptadores.
- Última gravação vence: descartado, perde dados em silêncio.
