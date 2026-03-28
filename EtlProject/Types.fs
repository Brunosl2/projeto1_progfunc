module Types

/// Representa um pedido da tabela Order
type Order = {
    Id: int
    ClientId: int
    OrderDate: string
    Status: string
    Origin: string
}

/// Representa um item de pedido da tabela OrderItem
type OrderItem = {
    OrderId: int
    ProductId: int
    Quantity: int
    Price: float
    Tax: float
}

/// Representa uma linha do inner join entre Order e OrderItem
type OrderRow = {
    OrderId: int
    Status: string
    Origin: string
    OrderDate: string
    Quantity: int
    Price: float
    Tax: float
}

/// Representa a saída agregada por pedido
type OrderSummary = {
    OrderId: int
    TotalAmount: float
    TotalTaxes: float
}