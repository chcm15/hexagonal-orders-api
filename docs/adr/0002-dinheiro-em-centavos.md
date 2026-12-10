# ADR 0002: Dinheiro em centavos inteiros

Status: aceito. Data: 2026-12-10.

## Contexto

Os valores são em reais (BRL). `float` e `double` não representam 0,10 com exatidão, e somas acumulam erro. `decimal` resolve a precisão, mas permite frações de centavo e cada fronteira (JSON, banco, cliente) trata a escala do seu jeito.

## Decisão

- Objeto de valor `Money` guarda um `long` de centavos. A moeda é fixa: BRL.
- Valor negativo é rejeitado na criação. Soma e multiplicação usam `checked`: estouro vira exceção, nunca um número errado.
- API e banco trafegam inteiros: `unitPriceCents` e `totalCents` no JSON, `bigint` no PostgreSQL.
- A formatação para pessoas (`R$ 1.234,56`) existe só no `ToString`, sem depender da cultura da máquina.

## Consequências

- Soma exata e igualdade trivial entre valores.
- Não existe meio centavo em lugar nenhum do sistema.
- O cliente precisa converter para exibir (4590 vira R$ 45,90).
- Rateio e desconto percentual, quando existirem, vão exigir uma regra explícita de arredondamento.
- Suportar outra moeda vai exigir guardar a moeda junto com o valor.

## Alternativas consideradas

- `decimal`: precisão adequada, mas escala variável e frações de centavo possíveis.
- `double`: descartado pelo erro de representação.
- Biblioteca de dinheiro: traria dependência para o domínio, contra o ADR 0001.
