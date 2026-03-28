open Transform
open Io

[<EntryPoint>]
let main argv =
    // Parâmetros: <orders.csv> <items.csv> <output.csv> <status> <origin> [monthly_output.csv]
    if argv.Length < 5 then
        eprintfn "Uso: EtlProject <orders.csv> <items.csv> <output.csv> <status> <origin> [monthly.csv]"
        1
    else
        let ordersPath  = argv.[0]
        let itemsPath   = argv.[1]
        let outputPath  = argv.[2]
        let status      = argv.[3]
        let origin      = argv.[4]

        // Extract
        let orders = readOrders ordersPath
        let items  = readOrderItems itemsPath

        // Transform
        let joined     = innerJoin orders items
        let filtered   = filterRows status origin joined
        let summaries  = summarizeOrders filtered

        // Load
        writeSummaries outputPath summaries
        printfn "Saída escrita em: %s (%d pedidos)" outputPath (List.length summaries)

        // Saída adicional (opcional): média por mês/ano
        if argv.Length >= 6 then
            let monthlyPath = argv.[5]
            let monthly = summarizeByMonth filtered
            writeMonthly monthlyPath monthly
            printfn "Resumo mensal escrito em: %s" monthlyPath

        0
