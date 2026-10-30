using Loja.Core;

namespace LojaMobile.Pages;

public sealed class ProdutosPage : BasePage
{
    private int _editingId;
    private List<Produto> _produtos = [];
    private readonly Entry _nome = Ui.Field("Nome do produto", "ProdutoNome");
    private readonly Entry _tipo = Ui.Field("Ex.: alimento, acessório…", "ProdutoTipo");
    private readonly Entry _preco = Ui.Field("Ex.: 19,90", "ProdutoPreco");
    private readonly Entry _estoque = Ui.Field("Ex.: 10", "ProdutoEstoque", Keyboard.Numeric);
    private readonly Label _formTitle = Ui.Text("Novo produto", 19, true);
    private readonly SearchBar _search = new() { Placeholder = "Buscar por nome ou tipo", AutomationId = "BuscarProdutos" };
    private readonly VerticalStackLayout _list = new() { Spacing = 12 };

    public ProdutosPage(LojaSession session) : base(session, "Produtos", "Gerencie o catálogo, os preços e o estoque disponível.")
    {
        _nome.MaxLength = _tipo.MaxLength = 50;
        _estoque.MaxLength = 10;
        Body.Children.Add(Ui.Card(_formTitle, Ui.Labeled("Nome · até 50 caracteres", _nome), Ui.Labeled("Tipo · até 50 caracteres", _tipo),
            Ui.Labeled("Preço unitário (R$)", _preco), Ui.Labeled("Estoque disponível", _estoque),
            Ui.Button("Salvar produto", async (_, _) => await RunAsync(SalvarAsync)),
            Ui.Button("Limpar / cancelar edição", (_, _) => Limpar(), secondary: true)));
        Body.Children.Add(_search);
        Body.Children.Add(_list);
        _search.TextChanged += (_, _) => Render();
    }

    protected override async Task RefreshAsync() { _produtos = await Session.BancoAsync(db => db.Produtos()); Render(); }

    private async Task SalvarAsync()
    {
        int id = _editingId;
        string nome = _nome.Text ?? "", tipo = _tipo.Text ?? "", preco = _preco.Text ?? "", estoque = _estoque.Text ?? "";
        await Session.BancoAsync(db => db.SalvarProduto(id, nome, tipo, preco, estoque));
        Limpar();
        await RefreshAsync();
        Notice(id == 0 ? "Produto cadastrado." : "Produto atualizado.");
    }

    private void Limpar()
    {
        _editingId = 0;
        _nome.Text = _tipo.Text = _preco.Text = _estoque.Text = "";
        _formTitle.Text = "Novo produto";
    }

    private void Render()
    {
        _list.Children.Clear();
        string busca = _search.Text?.Trim() ?? "";
        var filtrados = _produtos.Where(p => $"{p.NomeProduto} {p.Tipo}".Contains(busca, StringComparison.OrdinalIgnoreCase)).ToList();
        _list.Children.Add(Ui.Hint($"{filtrados.Count} produto(s) encontrado(s)"));
        foreach (var produto in filtrados)
        {
            var editar = Ui.Button("Editar", async (_, _) => await RunAsync(async () =>
            {
                _editingId = produto.CodigoProduto;
                _nome.Text = produto.NomeProduto;
                _tipo.Text = produto.Tipo;
                _preco.Text = (produto.Preco / 100m).ToString("F2", Formato.Portugues);
                _estoque.Text = produto.QtdEstoque.ToString();
                _formTitle.Text = $"Editar produto #{produto.CodigoProduto}";
                await ((ScrollView)((Grid)Content!).Children[1]).ScrollToAsync(0, 0, true);
            }), secondary: true);
            var excluir = Ui.Button("Excluir", async (_, _) => await RunAsync(async () =>
            {
                if (!await ConfirmAsync($"Excluir o produto {produto.NomeProduto}?")) return;
                await Session.BancoAsync(db => db.ExcluirProduto(produto.CodigoProduto));
                if (_editingId == produto.CodigoProduto) Limpar();
                await RefreshAsync();
                Notice("Produto excluído.");
            }), danger: true);
            _list.Children.Add(Ui.Card(Ui.Text(produto.NomeProduto, 18, true), Ui.Hint($"#{produto.CodigoProduto} · {produto.Tipo}"),
                Ui.Text(Formato.Dinheiro(produto.Preco), 22, true), Ui.Hint($"Em estoque: {produto.QtdEstoque}"), Ui.Actions(editar, excluir)));
        }
        if (filtrados.Count == 0) _list.Children.Add(Ui.Hint("Cadastre um produto ou ajuste a busca."));
    }
}
