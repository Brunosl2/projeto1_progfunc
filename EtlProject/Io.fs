module Io

open System.IO
open Types
open Transform

// ── Leitura de CSV ────────────────────────────────────────────────────────────

/// Lê um arquivo CSV e retorna as linhas sem o cabeçalho, divididas por vírgula
let private readCsvLines (path: string) : string[][] =
    File.ReadAllLines(path)
    |> Array.skip 1
    |> Array.map (fun line -> line.Split(','))

/// Lê o arquivo de Orders e retorna uma lista de Order
let readOrders (path: string) : Order list =
    readCsvLines path
    |> Array.map parseOrder
    |> Array.toList

/// Lê o arquivo de OrderItems e retorna uma lista de OrderItem
let readOrderItems (path: string) : OrderItem list =
    readCsvLines path
    |> Array.map parseOrderItem
    |> Array.toList

// ── Escrita de CSV ────────────────────────────────────────────────────────────

/// Serializa um OrderSummary para linha CSV
let private summaryToLine (s: OrderSummary) : string =
    sprintf "%d,%.2f,%.2f" s.OrderId s.TotalAmount s.TotalTaxes

/// Escreve a lista de OrderSummary em um arquivo CSV
let writeSummaries (path: string) (summaries: OrderSummary list) : unit =
    let header = "order_id,total_amount,total_taxes"
    let lines  = summaries |> List.map summaryToLine
    File.WriteAllLines(path, header :: lines)

/// Serializa uma linha de média mensal para CSV
let private monthlyToLine (year: int, month: int, avgAmount: float, avgTax: float) : string =
    sprintf "%d,%02d,%.2f,%.2f" year month avgAmount avgTax

/// Escreve o resumo mensal em um arquivo CSV
let writeMonthly (path: string) (rows: (int * int * float * float) list) : unit =
    let header = "year,month,avg_amount,avg_taxes"
    let lines  = rows |> List.map monthlyToLine
    File.WriteAllLines(path, header :: lines)
