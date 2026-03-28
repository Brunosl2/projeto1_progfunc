module Transform

open Types

// ── Helper Functions para construção de Records ──────────────────────────────

/// Constrói um Order a partir de um array de campos CSV
let parseOrder (fields: string[]) : Order =
    {
        Id        = int fields.[0]
        ClientId  = int fields.[1]
        OrderDate = fields.[2].Trim()
        Status    = fields.[3].Trim()
        Origin    = fields.[4].Trim()
    }

/// Constrói um OrderItem a partir de um array de campos CSV
let parseOrderItem (fields: string[]) : OrderItem =
    {
        OrderId   = int fields.[0]
        ProductId = int fields.[1]
        Quantity  = int fields.[2]
        Price     = float fields.[3]
        Tax       = float fields.[4]
    }

// ── Join ─────────────────────────────────────────────────────────────────────

/// Realiza o inner join entre Orders e OrderItems pelo OrderId
let innerJoin (orders: Order list) (items: OrderItem list) : OrderRow list =
    orders
    |> List.collect (fun order ->
        items
        |> List.filter (fun item -> item.OrderId = order.Id)
        |> List.map (fun item ->
            {
                OrderId   = order.Id
                Status    = order.Status
                Origin    = order.Origin
                OrderDate = order.OrderDate
                Quantity  = item.Quantity
                Price     = item.Price
                Tax       = item.Tax
            }))

// ── Filter ───────────────────────────────────────────────────────────────────

/// Filtra linhas por status e origin (parametrizável)
let filterRows (status: string) (origin: string) (rows: OrderRow list) : OrderRow list =
    rows
    |> List.filter (fun r -> r.Status = status && r.Origin = origin)

// ── Cálculos puros ───────────────────────────────────────────────────────────

/// Calcula a receita de uma linha (price * quantity)
let calcItemAmount (row: OrderRow) : float =
    row.Price * float row.Quantity

/// Calcula o imposto de uma linha (tax% * receita)
let calcItemTax (row: OrderRow) : float =
    row.Tax * calcItemAmount row

// ── Agregação por pedido ──────────────────────────────────────────────────────

/// Agrupa linhas por OrderId e calcula total_amount e total_taxes usando map e fold
let summarizeOrders (rows: OrderRow list) : OrderSummary list =
    rows
    |> List.groupBy (fun r -> r.OrderId)
    |> List.map (fun (orderId, groupRows) ->
        let totalAmount =
            groupRows |> List.fold (fun acc r -> acc + calcItemAmount r) 0.0
        let totalTaxes =
            groupRows |> List.fold (fun acc r -> acc + calcItemTax r) 0.0
        { OrderId = orderId; TotalAmount = totalAmount; TotalTaxes = totalTaxes })

// ── Saída adicional: média por mês/ano ────────────────────────────────────────

/// Extrai (ano, mês) de uma string ISO 8601 (YYYY-MM-DD)
let parseYearMonth (date: string) : int * int =
    let parts = date.Split('-')
    int parts.[0], int parts.[1]

/// Agrega a média de receita e impostos por mês e ano
let summarizeByMonth (rows: OrderRow list) : (int * int * float * float) list =
    rows
    |> List.groupBy (fun r -> parseYearMonth r.OrderDate)
    |> List.map (fun ((year, month), groupRows) ->
        let avgAmount =
            (groupRows |> List.fold (fun acc r -> acc + calcItemAmount r) 0.0)
            / float (List.length groupRows)
        let avgTax =
            (groupRows |> List.fold (fun acc r -> acc + calcItemTax r) 0.0)
            / float (List.length groupRows)
        (year, month, avgAmount, avgTax))
