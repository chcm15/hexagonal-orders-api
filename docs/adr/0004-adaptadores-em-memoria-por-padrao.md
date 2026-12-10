# ADR 0004: Adaptadores em memória como padrão

Status: aceito. Data: 2026-12-10.

## Contexto

Quem abre o repositório quer clonar e rodar em segundos, sem Docker, sem chave e sem serviço externo. Os testes de casos de uso também precisam ser rápidos e determinísticos.

## Decisão

- `Persistence:Provider` vale `InMemory` por padrão. PostgreSQL é opcional: `Persistence__Provider=Postgres` e `ConnectionStrings__Orders` por variável de ambiente, com o banco subindo pelo `docker compose`.
- O gateway de pagamento é sempre o simulado (`Payments.Fake`), idempotente por chave e sem rede.
- O repositório em memória guarda snapshots, não objetos vivos. Cada leitura reconstrói o agregado, como um banco faria, e a checagem de versão do ADR 0003 continua valendo.

## Consequências

- `dotnet run` e `dotnet test` funcionam numa máquina só com o SDK.
- Os mesmos casos de uso rodam com os dois adaptadores de persistência, o que comprova a porta.
- Dados somem quando o processo reinicia, e o modo em memória não serve para mais de uma instância.
- Os adaptadores podem divergir em comportamento. Os testes com Testcontainers rodam no CI para pegar isso.

## Alternativas consideradas

- Provedor InMemory do EF Core: não é relacional, esconde diferenças reais e não é recomendado para testes.
- SQLite: outro dialeto SQL e outro conjunto de migrations para manter.
- PostgreSQL obrigatório: aumenta a barreira para avaliar o projeto.
