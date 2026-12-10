# ADR 0001: Arquitetura hexagonal em vez de camadas tradicionais

Status: aceito. Data: 2026-12-10.

## Contexto

A API tem regra de negócio de verdade: estados do pedido, invariantes, pagamento idempotente. No modelo em camadas mais comum (controller, service, repository), o domínio costuma herdar dependências do ORM e do framework web. Testar uma regra passa a exigir banco ou servidor, e trocar a persistência mexe no meio do código.

## Decisão

Usar portas e adaptadores:

- `Orders.Domain` é C# puro: agregado, objetos de valor, eventos. Nenhuma referência a pacote ou projeto.
- `Orders.Application` tem os casos de uso e as portas que eles precisam: repositório, gateway de pagamento, relógio e publicador de eventos. Depende só do domínio.
- Cada adaptador implementa uma porta e não conhece os outros.
- `Orders.Api` é o adaptador de entrada e a raiz de composição: é o único projeto que referencia todos os adaptadores e escolhe quais ligar a partir da configuração.
- A regra de dependência é verificada por testes de arquitetura (NetArchTest), não por revisão.

## Consequências

- Domínio e casos de uso são testados em milissegundos, sem infraestrutura.
- Trocar memória por PostgreSQL é mudar configuração; o teste `ApiOnPostgresTests` prova isso.
- Há mais projetos e um mapeamento a manter (snapshot do domínio para o registro do banco).
- Quem espera controllers e services precisa ler o README antes de navegar.

## Alternativas consideradas

- Camadas tradicionais: menos arquivos, mas o domínio acaba anotado para o ORM e os testes de regra dependem de banco.
- Clean Architecture com mediador e mapeador automático: mesma ideia central com mais cerimônia (pipeline, handlers genéricos, perfis de mapeamento). Neste tamanho, o custo não se paga.
- Vertical slices: boa opção para muitas funcionalidades independentes, mas mostra menos o papel das portas, que é o objetivo aqui.
