# Relatório do Projeto ETL — Programação Funcional

## Declaração de uso de IA Generativa

Este projeto foi desenvolvido com auxílio do **Claude Code (Anthropic)**, uma IA generativa. A IA foi utilizada para escrever o código F#, estruturar os módulos, criar os testes e redigir este relatório. O aluno acompanhou e revisou cada etapa, validou os resultados gerados e direcionou as decisões de design.

---

## Objetivo

Construir um pipeline ETL em F# que:
1. **Extrai** dados de dois arquivos CSV (`order.csv` e `order_item.csv`)
2. **Transforma** os dados: realiza inner join, filtra por status/origin e agrega por pedido
3. **Carrega** o resultado em um novo arquivo CSV com `order_id`, `total_amount` e `total_taxes`

---

## Estrutura do Projeto

```
projeto/
├── EtlProject/                  # projeto principal (.NET Exe)
│   ├── EtlProject.fsproj
│   ├── Types.fs                 # tipos (Records)       — puro
│   ├── Transform.fs             # lógica de dados       — puro
│   ├── Io.fs                    # leitura/escrita CSV   — impuro
│   ├── Program.fs               # ponto de entrada      — impuro
│   ├── order.csv                # entrada (pedidos)
│   └── order_item.csv           # entrada (itens)
└── EtlProject.Tests/            # projeto de testes (xUnit)
    ├── EtlProject.Tests.fsproj
    └── Tests.fs                 # 25 testes das funções puras
```

A ordem dos arquivos no `.fsproj` é importante em F#: cada arquivo só pode referenciar módulos declarados antes dele. Por isso `Types.fs` vem primeiro e `Program.fs` vem por último.

---

## Etapa 1 — Definição dos Tipos (`Types.fs`)

Foram definidos quatro Records:

- **`Order`**: representa uma linha da tabela `order.csv` (id, client_id, order_date, status, origin)
- **`OrderItem`**: representa uma linha da tabela `order_item.csv` (order_id, product_id, quantity, price, tax)
- **`OrderRow`**: resultado do inner join entre `Order` e `OrderItem`; combina campos de ambas as tabelas em uma única estrutura flat
- **`OrderSummary`**: saída final por pedido (order_id, total_amount, total_taxes)

---

## Etapa 2 — Funções Puras (`Transform.fs`)

Todas as funções neste módulo são puras: não lêem arquivos, não escrevem em disco, não têm efeitos colaterais.

### Helper Functions (Requisito 6)

```fsharp
let parseOrder (fields: string[]) : Order
let parseOrderItem (fields: string[]) : OrderItem
```

Recebem um array de strings (campos de uma linha CSV) e constroem o Record correspondente. São usadas dentro de `Io.fs` como argumento de `Array.map`.

### Inner Join (Requisito Opcional 3)

```fsharp
let innerJoin (orders: Order list) (items: OrderItem list) : OrderRow list
```

Implementado com `List.collect` e `List.filter`: para cada `Order`, filtra os `OrderItem` cujo `order_id` bate e os mapeia para `OrderRow`. Pedidos sem itens são excluídos (comportamento de inner join).

### Filter (Requisito 2 — `filter`)

```fsharp
let filterRows (status: string) (origin: string) (rows: OrderRow list) : OrderRow list
```

Usa `List.filter` para manter apenas as linhas que batem com os parâmetros `status` e `origin` fornecidos em tempo de execução.

### Cálculos Unitários

```fsharp
let calcItemAmount (row: OrderRow) : float   // price × quantity
let calcItemTax    (row: OrderRow) : float   // tax% × (price × quantity)
```

Funções auxiliares puras usadas dentro de `summarizeOrders`.

### Agregação por Pedido (Requisito 2 — `map` e `fold`)

```fsharp
let summarizeOrders (rows: OrderRow list) : OrderSummary list
```

1. `List.groupBy` agrupa as linhas por `OrderId`
2. `List.map` transforma cada grupo em um `OrderSummary`
3. Dentro do `map`, `List.fold` acumula `TotalAmount` e `TotalTaxes`

### Saída Adicional por Mês/Ano (Requisito Opcional 6)

```fsharp
let parseYearMonth   (date: string) : int * int
let summarizeByMonth (rows: OrderRow list) : (int * int * float * float) list
```

`parseYearMonth` extrai `(ano, mês)` de strings no formato `YYYY-MM-DDThh:mm:ss` (ISO 8601) fazendo `Split('-')` e convertendo os dois primeiros tokens. `summarizeByMonth` usa `List.groupBy`, `List.map` e `List.fold` para calcular a média de receita e impostos agrupada por mês e ano.

---

## Etapa 3 — Funções Impuras (`Io.fs`)

### Leitura de CSV (Extract)

```fsharp
let readOrders     (path: string) : Order list
let readOrderItems (path: string) : OrderItem list
```

Ambas usam a função privada `readCsvLines` que:
1. Lê todas as linhas do arquivo com `File.ReadAllLines`
2. Pula o cabeçalho com `Array.skip 1`
3. Divide cada linha por vírgula com `Array.map (fun l -> l.Split(','))`

Os arrays de campos são então passados para `parseOrder` / `parseOrderItem` (helper functions do `Transform`) e convertidos para lista com `Array.toList`.

### Escrita de CSV (Load)

```fsharp
let writeSummaries (path: string) (summaries: OrderSummary list) : unit
let writeMonthly   (path: string) (rows: (int*int*float*float) list) : unit
```

Serializam os dados para strings CSV com `sprintf` e escrevem com `File.WriteAllLines`, precedendo as linhas com o cabeçalho correspondente.

---

## Etapa 4 — Programa Principal (`Program.fs`)

Orquestra o pipeline completo recebendo argumentos da linha de comando:

```
dotnet run -- <orders.csv> <items.csv> <output.csv> <status> <origin> [monthly.csv]
```

Fluxo:
```
readOrders → readOrderItems → innerJoin → filterRows → summarizeOrders → writeSummaries
                                                      ↓ (opcional)
                                               summarizeByMonth → writeMonthly
```

O argumento `monthly.csv` é opcional; se fornecido, a saída adicional é gerada.

---

## Etapa 5 — Testes (`EtlProject.Tests/Tests.fs`)

Projeto xUnit separado que referencia `EtlProject`. Cobre todas as funções puras de `Transform.fs`:

| Função testada | Casos de teste |
|---|---|
| `parseOrder` | campos corretos, status/origin variados, trim |
| `parseOrderItem` | campos corretos, conversão de float |
| `innerJoin` | sem correspondência, 1 item, N itens, pedido sem itens |
| `filterRows` | filtragem parcial, nenhum resultado, todos resultados |
| `calcItemAmount` | cálculo normal, qty=1, price=0 |
| `calcItemTax` | cálculo normal, tax=0 |
| `summarizeOrders` | 1 item, N itens (valores reais), múltiplos pedidos |
| `parseYearMonth` | data com hora, data simples |
| `summarizeByMonth` | agrupamento por mês, 1 item, meses distintos |

Total: **25 testes**, todos passando (`dotnet test`).

---

## Como reproduzir

```bash
# Compilar
cd EtlProject
dotnet build

# Executar (exemplo: pedidos Complete de origem O)
dotnet run -- order.csv order_item.csv output.csv Complete O monthly.csv

# Executar testes
cd ../EtlProject.Tests
dotnet test
```

---

## Requisitos Cumpridos

### Obrigatórios
1. ✅ Projeto em F#
2. ✅ `map`, `fold` e `filter` usados em `summarizeOrders`, `summarizeByMonth`, `filterRows`
3. ✅ Leitura e escrita de CSV (`Io.fs`)
4. ✅ Funções puras (`Transform.fs`) separadas das impuras (`Io.fs`, `Program.fs`)
5. ✅ Entrada carregada em `Order list` e `OrderItem list`
6. ✅ Helper functions `parseOrder` e `parseOrderItem`
7. ✅ Este relatório

### Opcionais
3. ✅ Inner join em F# (`innerJoin` em `Transform.fs`)
4. ✅ Projeto .NET com `.fsproj`
5. ✅ Docstrings (`///`) em todas as funções públicas
6. ✅ Saída adicional com média de receita e impostos por mês e ano
7. ✅ 25 testes completos das funções puras (`EtlProject.Tests`)
