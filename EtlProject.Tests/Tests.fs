module Tests

open Xunit
open Types
open Transform

// ── Helpers compartilhados ────────────────────────────────────────────────────

let private makeRow orderId status origin date qty price tax : OrderRow =
    { OrderId = orderId; Status = status; Origin = origin
      OrderDate = date; Quantity = qty; Price = price; Tax = tax }

// ── parseOrder ────────────────────────────────────────────────────────────────

[<Fact>]
let ``parseOrder constrói Order corretamente`` () =
    let fields = [| "1"; "112"; "2024-10-02T03:05:39"; "Pending"; "P" |]
    let result = parseOrder fields
    Assert.Equal(1,        result.Id)
    Assert.Equal(112,      result.ClientId)
    Assert.Equal("2024-10-02T03:05:39", result.OrderDate)
    Assert.Equal("Pending", result.Status)
    Assert.Equal("P",      result.Origin)

[<Fact>]
let ``parseOrder lida com status Complete e origin O`` () =
    let fields = [| "2"; "117"; "2024-08-17T03:05:39"; "Complete"; "O" |]
    let result = parseOrder fields
    Assert.Equal(2,          result.Id)
    Assert.Equal("Complete", result.Status)
    Assert.Equal("O",        result.Origin)

[<Fact>]
let ``parseOrder faz trim nos campos de texto`` () =
    let fields = [| "5"; "103"; " 2024-06-05T03:05:39 "; " Complete "; " O " |]
    let result = parseOrder fields
    Assert.Equal("2024-06-05T03:05:39", result.OrderDate)
    Assert.Equal("Complete",            result.Status)
    Assert.Equal("O",                   result.Origin)

// ── parseOrderItem ────────────────────────────────────────────────────────────

[<Fact>]
let ``parseOrderItem constrói OrderItem corretamente`` () =
    let fields = [| "2"; "203"; "7"; "110.37"; "0.15" |]
    let result = parseOrderItem fields
    Assert.Equal(2,      result.OrderId)
    Assert.Equal(203,    result.ProductId)
    Assert.Equal(7,      result.Quantity)
    Assert.Equal(110.37, result.Price)
    Assert.Equal(0.15,   result.Tax)

[<Fact>]
let ``parseOrderItem converte price e tax para float`` () =
    let fields = [| "1"; "210"; "7"; "12.79"; "0.08" |]
    let result = parseOrderItem fields
    Assert.Equal(12.79, result.Price)
    Assert.Equal(0.08,  result.Tax)

// ── innerJoin ─────────────────────────────────────────────────────────────────

[<Fact>]
let ``innerJoin retorna lista vazia se não há correspondência`` () =
    let orders = [ { Id=1; ClientId=1; OrderDate="2024-01-01"; Status="Complete"; Origin="O" } ]
    let items  = [ { OrderId=99; ProductId=1; Quantity=1; Price=10.0; Tax=0.1 } ]
    let result = innerJoin orders items
    Assert.Empty(result)

[<Fact>]
let ``innerJoin retorna uma linha para um pedido com um item`` () =
    let orders = [ { Id=1; ClientId=1; OrderDate="2024-01-01"; Status="Complete"; Origin="O" } ]
    let items  = [ { OrderId=1; ProductId=100; Quantity=2; Price=50.0; Tax=0.1 } ]
    let result = innerJoin orders items
    Assert.Single(result) |> ignore
    Assert.Equal(1,          result.[0].OrderId)
    Assert.Equal("Complete", result.[0].Status)
    Assert.Equal(2,          result.[0].Quantity)
    Assert.Equal(50.0,       result.[0].Price)

[<Fact>]
let ``innerJoin retorna múltiplas linhas para pedido com vários itens`` () =
    let orders = [ { Id=2; ClientId=2; OrderDate="2024-08-17"; Status="Complete"; Origin="O" } ]
    let items  = [
        { OrderId=2; ProductId=203; Quantity=7; Price=110.37; Tax=0.15 }
        { OrderId=2; ProductId=202; Quantity=9; Price=98.17;  Tax=0.08 }
        { OrderId=2; ProductId=229; Quantity=6; Price=85.17;  Tax=0.06 }
    ]
    let result = innerJoin orders items
    Assert.Equal(3, List.length result)
    Assert.True(result |> List.forall (fun r -> r.OrderId = 2))

[<Fact>]
let ``innerJoin ignora pedidos sem itens`` () =
    let orders = [
        { Id=1; ClientId=1; OrderDate="2024-01-01"; Status="Complete"; Origin="O" }
        { Id=2; ClientId=2; OrderDate="2024-01-02"; Status="Pending";  Origin="P" }
    ]
    let items = [ { OrderId=1; ProductId=100; Quantity=1; Price=10.0; Tax=0.1 } ]
    let result = innerJoin orders items
    Assert.Single(result) |> ignore
    Assert.Equal(1, result.[0].OrderId)

// ── filterRows ────────────────────────────────────────────────────────────────

[<Fact>]
let ``filterRows retorna apenas linhas com status e origin correspondentes`` () =
    let rows = [
        makeRow 1 "Complete" "O" "2024-01-01" 1 10.0 0.1
        makeRow 2 "Pending"  "O" "2024-01-02" 1 10.0 0.1
        makeRow 3 "Complete" "P" "2024-01-03" 1 10.0 0.1
        makeRow 4 "Complete" "O" "2024-01-04" 1 10.0 0.1
    ]
    let result = filterRows "Complete" "O" rows
    Assert.Equal(2, List.length result)
    Assert.True(result |> List.forall (fun r -> r.OrderId = 1 || r.OrderId = 4))

[<Fact>]
let ``filterRows retorna lista vazia se nenhuma linha bate`` () =
    let rows = [ makeRow 1 "Pending" "P" "2024-01-01" 1 10.0 0.1 ]
    let result = filterRows "Complete" "O" rows
    Assert.Empty(result)

[<Fact>]
let ``filterRows retorna tudo se todas as linhas batem`` () =
    let rows = [
        makeRow 1 "Complete" "O" "2024-01-01" 2 50.0 0.1
        makeRow 2 "Complete" "O" "2024-01-02" 3 30.0 0.2
    ]
    let result = filterRows "Complete" "O" rows
    Assert.Equal(2, List.length result)

// ── calcItemAmount ────────────────────────────────────────────────────────────

[<Fact>]
let ``calcItemAmount multiplica price por quantity`` () =
    let row = makeRow 1 "Complete" "O" "2024-01-01" 7 110.37 0.15
    Assert.Equal(772.59, calcItemAmount row, 2)

[<Fact>]
let ``calcItemAmount com quantidade 1 retorna o próprio price`` () =
    let row = makeRow 1 "Complete" "O" "2024-01-01" 1 139.42 0.12
    Assert.Equal(139.42, calcItemAmount row, 2)

[<Fact>]
let ``calcItemAmount com price zero retorna zero`` () =
    let row = makeRow 1 "Complete" "O" "2024-01-01" 5 0.0 0.1
    Assert.Equal(0.0, calcItemAmount row, 2)

// ── calcItemTax ───────────────────────────────────────────────────────────────

[<Fact>]
let ``calcItemTax é tax vezes a receita do item`` () =
    let row = makeRow 1 "Complete" "O" "2024-01-01" 7 110.37 0.15
    // receita = 7 * 110.37 = 772.59; imposto = 0.15 * 772.59 = 115.8885
    Assert.Equal(115.89, calcItemTax row, 2)

[<Fact>]
let ``calcItemTax com tax zero retorna zero`` () =
    let row = makeRow 1 "Complete" "O" "2024-01-01" 3 50.0 0.0
    Assert.Equal(0.0, calcItemTax row, 2)

// ── summarizeOrders ───────────────────────────────────────────────────────────

[<Fact>]
let ``summarizeOrders agrega corretamente um pedido com um item`` () =
    let rows = [ makeRow 1 "Complete" "O" "2024-01-01" 2 500.0 0.10 ]
    let result = summarizeOrders rows
    Assert.Single(result) |> ignore
    let s = result.[0]
    Assert.Equal(1,      s.OrderId)
    Assert.Equal(1000.0, s.TotalAmount, 2)
    Assert.Equal(100.0,  s.TotalTaxes,  2)

[<Fact>]
let ``summarizeOrders agrega corretamente pedido com múltiplos itens`` () =
    let rows = [
        makeRow 2 "Complete" "O" "2024-08-17" 7 110.37 0.15
        makeRow 2 "Complete" "O" "2024-08-17" 9  98.17 0.08
        makeRow 2 "Complete" "O" "2024-08-17" 6  85.17 0.06
        makeRow 2 "Complete" "O" "2024-08-17" 8 101.87 0.13
    ]
    let result = summarizeOrders rows
    Assert.Single(result) |> ignore
    let s = result.[0]
    Assert.Equal(2,       s.OrderId)
    Assert.Equal(2982.10, s.TotalAmount, 1)
    Assert.Equal(323.18,  s.TotalTaxes,  1)

[<Fact>]
let ``summarizeOrders retorna um resumo por pedido distinto`` () =
    let rows = [
        makeRow 1 "Complete" "O" "2024-01-01" 1 100.0 0.1
        makeRow 2 "Complete" "O" "2024-01-02" 1 200.0 0.2
        makeRow 1 "Complete" "O" "2024-01-01" 2  50.0 0.05
    ]
    let result = summarizeOrders rows
    Assert.Equal(2, List.length result)

// ── parseYearMonth ────────────────────────────────────────────────────────────

[<Fact>]
let ``parseYearMonth extrai ano e mês de data ISO com hora`` () =
    let (year, month) = parseYearMonth "2024-08-17T03:05:39"
    Assert.Equal(2024, year)
    Assert.Equal(8,    month)

[<Fact>]
let ``parseYearMonth extrai ano e mês de data simples`` () =
    let (year, month) = parseYearMonth "2025-01-08"
    Assert.Equal(2025, year)
    Assert.Equal(1,    month)

// ── summarizeByMonth ──────────────────────────────────────────────────────────

[<Fact>]
let ``summarizeByMonth agrupa corretamente por ano e mês`` () =
    let rows = [
        makeRow 1 "Complete" "O" "2024-06-05T00:00:00" 2 161.18 0.18
        makeRow 5 "Complete" "O" "2024-06-05T00:00:00" 1  95.14 0.15
        makeRow 8 "Complete" "O" "2024-11-07T00:00:00" 2  51.42 0.07
    ]
    let result = summarizeByMonth rows
    Assert.Equal(2, List.length result)

[<Fact>]
let ``summarizeByMonth com um item retorna a receita dele como média`` () =
    let rows = [ makeRow 8 "Complete" "O" "2024-11-07T00:00:00" 2 51.42 0.07 ]
    let result = summarizeByMonth rows
    Assert.Single(result) |> ignore
    let (year, month, avgAmt, avgTax) = result.[0]
    Assert.Equal(2024,   year)
    Assert.Equal(11,     month)
    Assert.Equal(102.84, avgAmt, 2)
    Assert.Equal(7.20,   avgTax, 2)

[<Fact>]
let ``summarizeByMonth meses diferentes não se misturam`` () =
    let rows = [
        makeRow 1 "Complete" "O" "2024-06-01" 1 100.0 0.1
        makeRow 2 "Complete" "O" "2024-07-01" 1 200.0 0.2
    ]
    let result = summarizeByMonth rows
    Assert.Equal(2, List.length result)
    let jun = result |> List.find (fun (_, m, _, _) -> m = 6)
    let jul = result |> List.find (fun (_, m, _, _) -> m = 7)
    let (_, _, avgJun, _) = jun
    let (_, _, avgJul, _) = jul
    Assert.Equal(100.0, avgJun, 2)
    Assert.Equal(200.0, avgJul, 2)
