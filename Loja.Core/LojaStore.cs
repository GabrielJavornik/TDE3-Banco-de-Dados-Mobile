using SQLite;

namespace Loja.Core;

/// <summary>Acesso SQLite e regras de negócio compartilhados pelo app e pelas verificações.</summary>
public sealed class LojaStore : IDisposable
{
    private static readonly Lazy<bool> SQLiteReady = new(() => { SQLitePCL.Batteries_V2.Init(); return true; });
    private readonly SQLiteConnection _db;
    private readonly object _gate = new();

    public LojaStore(string caminho)
    {
        _ = SQLiteReady.Value;
        string fullPath = Path.GetFullPath(caminho);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        _db = new SQLiteConnection(fullPath);
        _db.BusyTimeout = TimeSpan.FromSeconds(5);
        _db.Execute("PRAGMA foreign_keys = ON");
        foreach (string sql in Esquema.Comandos) _db.Execute(sql);
    }

    public ResumoBanco Resumo()
    {
        lock (_gate) return new(_db.ExecuteScalar<int>("SELECT COUNT(*) FROM Cliente"),
            _db.ExecuteScalar<int>("SELECT COUNT(*) FROM Produto"),
            _db.ExecuteScalar<int>("SELECT COUNT(*) FROM Compra"),
            _db.ExecuteScalar<int>("SELECT COUNT(*) FROM ItemCompra"));
    }

    public List<Cliente> Clientes() { lock (_gate) return _db.Query<Cliente>("SELECT * FROM Cliente ORDER BY Nome COLLATE NOCASE, CodigoCliente"); }
    public List<Produto> Produtos() { lock (_gate) return _db.Query<Produto>("SELECT * FROM Produto ORDER BY NomeProduto COLLATE NOCASE, CodigoProduto"); }
    public Cliente ObterCliente(int id) { Validacao.Id(id, "um cliente"); lock (_gate) return ClienteExiste(id); }
    public Produto ObterProduto(int id) { Validacao.Id(id, "um produto"); lock (_gate) return ProdutoExiste(id); }

    public int SalvarCliente(int id, string? nome, string? rg, string? telefone)
    {
        // Toda validação sintática ocorre antes da primeira consulta/gravação.
        string nomeValido = Validacao.Texto(nome, "Nome");
        long rgValido = Validacao.Rg(rg);
        string telefoneValido = Validacao.Telefone(telefone);
        if (id < 0) throw new RegraNegocioException("Código de cliente inválido.");
        lock (_gate)
        {
            if (id > 0) ClienteExiste(id);
            if (_db.ExecuteScalar<int>("SELECT COUNT(*) FROM Cliente WHERE RG = ? AND CodigoCliente <> ?", rgValido, id) > 0)
                throw new RegraNegocioException("Já existe um cliente com esse RG.");
            var cliente = new Cliente { CodigoCliente = id, Nome = nomeValido, RG = rgValido, Telefone = telefoneValido };
            if (id == 0) _db.Insert(cliente); else _db.Update(cliente);
            return cliente.CodigoCliente;
        }
    }

    public void ExcluirCliente(int id)
    {
        Validacao.Id(id, "um cliente");
        lock (_gate)
        {
            ClienteExiste(id);
            if (_db.ExecuteScalar<int>("SELECT COUNT(*) FROM Compra WHERE CodigoCliente = ?", id) > 0)
                throw new RegraNegocioException("Esse cliente possui compras. Exclua ou transfira as compras antes de remover o cadastro.");
            _db.Delete<Cliente>(id);
        }
    }

    public int SalvarProduto(int id, string? nome, string? tipo, string? preco, string? estoque)
    {
        string nomeValido = Validacao.Texto(nome, "Nome do produto");
        string tipoValido = Validacao.Texto(tipo, "Tipo");
        long precoValido = Validacao.Preco(preco);
        int estoqueValido = Validacao.Inteiro(estoque, "Estoque", aceitarZero: true);
        if (id < 0) throw new RegraNegocioException("Código de produto inválido.");
        lock (_gate)
        {
            if (id > 0) ProdutoExiste(id);
            var produto = new Produto { CodigoProduto = id, NomeProduto = nomeValido, Tipo = tipoValido, Preco = precoValido, QtdEstoque = estoqueValido };
            if (id == 0) _db.Insert(produto); else _db.Update(produto);
            return produto.CodigoProduto;
        }
    }

    public void ExcluirProduto(int id)
    {
        Validacao.Id(id, "um produto");
        lock (_gate)
        {
            ProdutoExiste(id);
            if (_db.ExecuteScalar<int>("SELECT COUNT(*) FROM ItemCompra WHERE CodigoProduto = ?", id) > 0)
                throw new RegraNegocioException("Esse produto faz parte de compras. Remova os itens vinculados antes de excluir o produto.");
            _db.Delete<Produto>(id);
        }
    }

    public List<CompraResumo> Compras()
    {
        lock (_gate) return _db.Query<CompraResumo>("""
            SELECT c.CodigoCompra, c.CodigoCliente, cl.Nome AS ClienteNome, c.DataCompra, c.ValorTotal,
                (SELECT COUNT(*) FROM ItemCompra i WHERE i.CodigoCompra = c.CodigoCompra) AS TotalItens
            FROM Compra c JOIN Cliente cl ON cl.CodigoCliente = c.CodigoCliente
            ORDER BY c.DataCompra DESC, c.CodigoCompra DESC
            """);
    }

    public Compra ObterCompra(int id) { Validacao.Id(id, "uma compra"); lock (_gate) return CompraExiste(id); }

    public List<ItemResumo> Itens(int compraId)
    {
        Validacao.Id(compraId, "uma compra");
        lock (_gate)
        {
            CompraExiste(compraId);
            return _db.Query<ItemResumo>("""
                SELECT i.CodigoItem, i.CodigoCompra, i.CodigoProduto, p.NomeProduto,
                    i.Quantidade, i.ValorParcial
                FROM ItemCompra i JOIN Produto p ON p.CodigoProduto = i.CodigoProduto
                WHERE i.CodigoCompra = ? ORDER BY i.CodigoItem
                """, compraId);
        }
    }

    public int CriarCompra(int clienteId, DateTime data, int produtoId, int quantidade)
    {
        Validacao.Id(clienteId, "um cliente");
        string dataValida = Validacao.Data(data);
        Validacao.Id(produtoId, "um produto para o primeiro item");
        Validacao.Quantidade(quantidade);
        lock (_gate)
        {
            int id = 0;
            _db.RunInTransaction(() =>
            {
                ClienteExiste(clienteId);
                var produto = ProdutoExiste(produtoId);
                var compra = new Compra { CodigoCliente = clienteId, DataCompra = dataValida };
                _db.Insert(compra);
                id = compra.CodigoCompra;
                GravarItem(id, 0, produto, quantidade);
                RecalcularTotal(id);
            });
            return id;
        }
    }

    public void AtualizarCompra(int id, int clienteId, DateTime data)
    {
        Validacao.Id(id, "uma compra");
        Validacao.Id(clienteId, "um cliente");
        string dataValida = Validacao.Data(data);
        lock (_gate)
        {
            var compra = CompraExiste(id);
            ClienteExiste(clienteId);
            compra.CodigoCliente = clienteId;
            compra.DataCompra = dataValida;
            _db.Update(compra);
        }
    }

    public int SalvarItem(int compraId, int itemId, int produtoId, int quantidade)
    {
        Validacao.Id(compraId, "uma compra");
        Validacao.Id(produtoId, "um produto");
        Validacao.Quantidade(quantidade);
        if (itemId < 0) throw new RegraNegocioException("Código de item inválido.");
        lock (_gate)
        {
            int id = 0;
            _db.RunInTransaction(() =>
            {
                CompraExiste(compraId);
                id = GravarItem(compraId, itemId, ProdutoExiste(produtoId), quantidade);
                RecalcularTotal(compraId);
            });
            return id;
        }
    }

    public void ExcluirItem(int compraId, int itemId)
    {
        Validacao.Id(compraId, "uma compra");
        Validacao.Id(itemId, "um item");
        lock (_gate)
        {
            _db.RunInTransaction(() =>
            {
                CompraExiste(compraId);
                var item = ItemExiste(compraId, itemId);
                if (_db.ExecuteScalar<int>("SELECT COUNT(*) FROM ItemCompra WHERE CodigoCompra = ?", compraId) <= 1)
                    throw new RegraNegocioException("A compra precisa ter pelo menos um item. Para remover o último, exclua a compra inteira.");
                AjustarEstoque(item.CodigoProduto, item.Quantidade);
                _db.Delete<ItemCompra>(itemId);
                RecalcularTotal(compraId);
            });
        }
    }

    public void ExcluirCompra(int id)
    {
        Validacao.Id(id, "uma compra");
        lock (_gate)
        {
            _db.RunInTransaction(() =>
            {
                CompraExiste(id);
                foreach (var item in _db.Query<ItemCompra>("SELECT * FROM ItemCompra WHERE CodigoCompra = ?", id))
                    AjustarEstoque(item.CodigoProduto, item.Quantidade);
                // A chave estrangeira ON DELETE CASCADE remove os itens na mesma transação.
                _db.Delete<Compra>(id);
            });
        }
    }

    private int GravarItem(int compraId, int itemId, Produto produto, int quantidade)
    {
        long precoUnitario = produto.Preco;
        if (itemId > 0)
        {
            var anterior = ItemExiste(compraId, itemId);
            // Alterar quantidade mantém o preço original; trocar produto usa o preço atual.
            if (anterior.CodigoProduto == produto.CodigoProduto)
                precoUnitario = anterior.ValorParcial / anterior.Quantidade;
            AjustarEstoque(anterior.CodigoProduto, anterior.Quantidade);
        }
        long parcial = checked(precoUnitario * quantidade);
        if (parcial > Validacao.MaxTotal)
            throw new RegraNegocioException("O valor desse item excede o limite de uma compra.");
        AjustarEstoque(produto.CodigoProduto, -quantidade);
        var item = new ItemCompra { CodigoItem = itemId, CodigoCompra = compraId,
            CodigoProduto = produto.CodigoProduto, Quantidade = quantidade, ValorParcial = parcial };
        if (itemId == 0) _db.Insert(item); else _db.Update(item);
        return item.CodigoItem;
    }

    private void AjustarEstoque(int produtoId, int diferenca)
    {
        var produto = ProdutoExiste(produtoId);
        long novo = (long)produto.QtdEstoque + diferenca;
        if (novo < 0)
            throw new RegraNegocioException($"Estoque insuficiente para {produto.NomeProduto}. Disponível: {produto.QtdEstoque}.");
        if (novo > int.MaxValue)
            throw new RegraNegocioException("A devolução ultrapassa o limite do estoque. Ajuste o cadastro do produto.");
        _db.Execute("UPDATE Produto SET QtdEstoque = ? WHERE CodigoProduto = ?", (int)novo, produtoId);
    }

    private void RecalcularTotal(int compraId)
    {
        long total = 0;
        foreach (long parcial in _db.Query<ItemCompra>("SELECT * FROM ItemCompra WHERE CodigoCompra = ?", compraId).Select(i => i.ValorParcial))
        {
            total = checked(total + parcial);
            if (total > Validacao.MaxTotal) throw new RegraNegocioException("O total da compra excede o limite permitido.");
        }
        _db.Execute("UPDATE Compra SET ValorTotal = ? WHERE CodigoCompra = ?", total, compraId);
    }

    private Cliente ClienteExiste(int id) => _db.Find<Cliente>(id) ?? throw new RegraNegocioException("Cliente não encontrado. Atualize a lista.");
    private Produto ProdutoExiste(int id) => _db.Find<Produto>(id) ?? throw new RegraNegocioException("Produto não encontrado. Atualize a lista.");
    private Compra CompraExiste(int id) => _db.Find<Compra>(id) ?? throw new RegraNegocioException("Compra não encontrada. Atualize a lista.");
    private ItemCompra ItemExiste(int compraId, int itemId) => _db.Find<ItemCompra>(itemId) is { } item && item.CodigoCompra == compraId
        ? item : throw new RegraNegocioException("O item não pertence a essa compra ou já foi excluído.");

    public void Dispose() { lock (_gate) _db.Dispose(); }
}
