namespace Loja.Core;

public static class Esquema
{
    // Os nomes e relacionamentos seguem as quatro entidades do modelo lógico do TDE.
    public static readonly string[] Comandos =
    [
        """
        CREATE TABLE IF NOT EXISTS Cliente (
            CodigoCliente INTEGER PRIMARY KEY AUTOINCREMENT,
            Nome TEXT NOT NULL CHECK(length(trim(Nome)) BETWEEN 1 AND 50),
            RG INTEGER NOT NULL UNIQUE CHECK(RG BETWEEN 1 AND 9999999999),
            Telefone TEXT NOT NULL CHECK(length(Telefone) BETWEEN 10 AND 14))
        """,
        """
        CREATE TABLE IF NOT EXISTS Produto (
            CodigoProduto INTEGER PRIMARY KEY AUTOINCREMENT,
            NomeProduto TEXT NOT NULL CHECK(length(trim(NomeProduto)) BETWEEN 1 AND 50),
            Tipo TEXT NOT NULL CHECK(length(trim(Tipo)) BETWEEN 1 AND 50),
            Preco INTEGER NOT NULL CHECK(Preco BETWEEN 1 AND 9999999999),
            QtdEstoque INTEGER NOT NULL CHECK(QtdEstoque BETWEEN 0 AND 2147483647))
        """,
        """
        CREATE TABLE IF NOT EXISTS Compra (
            CodigoCompra INTEGER PRIMARY KEY AUTOINCREMENT,
            DataCompra TEXT NOT NULL CHECK(length(DataCompra) = 10),
            ValorTotal INTEGER NOT NULL CHECK(ValorTotal BETWEEN 0 AND 999999999999),
            CodigoCliente INTEGER NOT NULL REFERENCES Cliente(CodigoCliente) ON DELETE RESTRICT)
        """,
        """
        CREATE TABLE IF NOT EXISTS ItemCompra (
            CodigoItem INTEGER PRIMARY KEY AUTOINCREMENT,
            CodigoProduto INTEGER NOT NULL REFERENCES Produto(CodigoProduto) ON DELETE RESTRICT,
            CodigoCompra INTEGER NOT NULL REFERENCES Compra(CodigoCompra) ON DELETE CASCADE,
            Quantidade INTEGER NOT NULL CHECK(Quantidade BETWEEN 1 AND 1000000),
            ValorParcial INTEGER NOT NULL CHECK(ValorParcial BETWEEN 1 AND 999999999999))
        """,
        "CREATE INDEX IF NOT EXISTS IX_Compra_Cliente ON Compra(CodigoCliente)",
        "CREATE INDEX IF NOT EXISTS IX_ItemCompra_Compra ON ItemCompra(CodigoCompra)",
        "CREATE INDEX IF NOT EXISTS IX_ItemCompra_Produto ON ItemCompra(CodigoProduto)"
    ];
}
