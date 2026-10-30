using System.Globalization;
using SQLite;

namespace Loja.Core;

[Table("Cliente")]
public sealed class Cliente
{
    [PrimaryKey, AutoIncrement] public int CodigoCliente { get; set; }
    public string Nome { get; set; } = "";
    public long RG { get; set; }
    public string Telefone { get; set; } = "";
    public override string ToString() => $"#{CodigoCliente} · {Nome}";
}

[Table("Produto")]
public sealed class Produto
{
    [PrimaryKey, AutoIncrement] public int CodigoProduto { get; set; }
    public string NomeProduto { get; set; } = "";
    public string Tipo { get; set; } = "";
    // SQLite não tem MONEY: os três campos monetários do modelo são inteiros em centavos.
    public long Preco { get; set; }
    public int QtdEstoque { get; set; }
    public override string ToString() => $"{NomeProduto} · {Formato.Dinheiro(Preco)} · estoque {QtdEstoque}";
}

[Table("Compra")]
public sealed class Compra
{
    [PrimaryKey, AutoIncrement] public int CodigoCompra { get; set; }
    public string DataCompra { get; set; } = "";
    public long ValorTotal { get; set; }
    public int CodigoCliente { get; set; }
}

[Table("ItemCompra")]
public sealed class ItemCompra
{
    [PrimaryKey, AutoIncrement] public int CodigoItem { get; set; }
    public int CodigoProduto { get; set; }
    public int CodigoCompra { get; set; }
    public int Quantidade { get; set; }
    public long ValorParcial { get; set; }
}

public sealed class CompraResumo
{
    public int CodigoCompra { get; set; }
    public int CodigoCliente { get; set; }
    public string ClienteNome { get; set; } = "";
    public string DataCompra { get; set; } = "";
    public long ValorTotal { get; set; }
    public int TotalItens { get; set; }
}

public sealed class ItemResumo
{
    public int CodigoItem { get; set; }
    public int CodigoCompra { get; set; }
    public int CodigoProduto { get; set; }
    public string NomeProduto { get; set; } = "";
    public int Quantidade { get; set; }
    public long ValorParcial { get; set; }
    [Ignore] public long PrecoUnitario => Quantidade > 0 ? ValorParcial / Quantidade : 0;
}

public sealed record ResumoBanco(int Clientes, int Produtos, int Compras, int Itens);

public static class Formato
{
    public static readonly CultureInfo Portugues = CultureInfo.GetCultureInfo("pt-BR");
    public static string Dinheiro(long centavos) => (centavos / 100m).ToString("C2", Portugues);
    public static string Data(string data) => DateTime.ParseExact(data, "yyyy-MM-dd", CultureInfo.InvariantCulture).ToString("dd/MM/yyyy");
}
