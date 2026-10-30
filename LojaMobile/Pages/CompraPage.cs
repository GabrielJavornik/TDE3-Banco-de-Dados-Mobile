using System.Globalization;
using Loja.Core;

namespace LojaMobile.Pages;

public sealed class CompraPage : BasePage
{
    private int _compraId;
    private int _itemId;
    private readonly Picker _cliente = Ui.Picker("Selecione um cliente", "CompraCliente");
    private readonly DatePicker _data = new() { Date = DateTime.Today, MinimumDate = new DateTime(1900, 1, 1), MaximumDate = DateTime.Today, Format = "dd/MM/yyyy", AutomationId = "CompraData" };
    private readonly Picker _produto = Ui.Picker("Selecione um produto", "ItemProduto");
    private readonly Entry _quantidade = Ui.Field("Ex.: 1", "ItemQuantidade", Keyboard.Numeric);
    private readonly Label _itemTitle = Ui.Text("Primeiro item", 19, true);
    private readonly Label _total = Ui.Text("A compra será salva com seu primeiro item.", 21, true);
    private readonly Label _help = Ui.Hint("Escolha um cliente, a data e o primeiro item. Nada é gravado antes de salvar.");
    private readonly VerticalStackLayout _itens = new() { Spacing = 12 };
    private readonly Button _saveHeader;
    private readonly Button _saveItem;
    private readonly Button _cancelItem;

    public CompraPage(LojaSession session, int compraId = 0) : base(session, compraId == 0 ? "Nova compra" : $"Compra #{compraId}", "Cada compra pertence a um cliente e contém um ou mais itens.")
    {
        _compraId = compraId;
        _quantidade.MaxLength = 7;
        _saveHeader = Ui.Button(compraId == 0 ? "Salvar compra com primeiro item" : "Salvar cliente e data", async (_, _) => await RunAsync(SalvarCabecalhoAsync));
        _saveItem = Ui.Button("Adicionar item", async (_, _) => await RunAsync(SalvarItemAsync));
        _cancelItem = Ui.Button("Limpar / cancelar edição do item", (_, _) => LimparItem(), secondary: true);
        Body.Children.Add(Ui.Card(Ui.Text("Dados da compra", 19, true), Ui.Labeled("Cliente", _cliente), Ui.Labeled("Data da compra", _data), _help));
        Body.Children.Add(Ui.Card(_itemTitle, Ui.Labeled("Produto e estoque disponível", _produto), Ui.Labeled("Quantidade · inteiro maior que zero", _quantidade),
            Ui.Hint("O preço é obtido no cadastro"), _saveItem, _cancelItem));
        Body.Children.Add(_saveHeader);
        Body.Children.Add(Ui.Card(Ui.Hint("TOTAL DA COMPRA"), _total));
        Body.Children.Add(_itens);
        AtualizarModo();
    }

    protected override async Task RefreshAsync()
    {
        int clienteAnterior = (_cliente.SelectedItem as Cliente)?.CodigoCliente ?? 0;
        int produtoAnterior = (_produto.SelectedItem as Produto)?.CodigoProduto ?? 0;
        var dados = await Session.BancoAsync(db => (Clientes: db.Clientes(), Produtos: db.Produtos(),
            Compra: _compraId > 0 ? db.ObterCompra(_compraId) : null,
            Itens: _compraId > 0 ? db.Itens(_compraId) : new List<ItemResumo>()));
        _cliente.ItemsSource = dados.Clientes;
        _produto.ItemsSource = dados.Produtos;
        _cliente.SelectedItem = dados.Clientes.FirstOrDefault(c => c.CodigoCliente == (dados.Compra?.CodigoCliente ?? clienteAnterior));
        _produto.SelectedItem = dados.Produtos.FirstOrDefault(p => p.CodigoProduto == produtoAnterior);
        if (dados.Compra is not null)
        {
            _data.Date = DateTime.ParseExact(dados.Compra.DataCompra, "yyyy-MM-dd", CultureInfo.InvariantCulture);
            _total.Text = Formato.Dinheiro(dados.Compra.ValorTotal);
        }
        if (dados.Clientes.Count == 0 || dados.Produtos.Count == 0)
            _help.Text = "Cadastre primeiro um cliente e um produto no menu principal. Depois retorne a esta página.";
        else
            _help.Text = _compraId == 0 ? "A compra e o primeiro item serão gravados juntos." : "";
        _help.IsVisible = !string.IsNullOrEmpty(_help.Text);
        RenderItens(dados.Itens);
        AtualizarModo();
    }

    private async Task SalvarCabecalhoAsync()
    {
        int clienteId = (_cliente.SelectedItem as Cliente)?.CodigoCliente ?? 0;
        DateTime data = _data.Date ?? throw new RegraNegocioException("Selecione a data da compra.");
        if (_compraId == 0)
        {
            int produtoId = (_produto.SelectedItem as Produto)?.CodigoProduto ?? 0;
            int quantidade = Validacao.Inteiro(_quantidade.Text, "Quantidade");
            _compraId = await Session.BancoAsync(db => db.CriarCompra(clienteId, data, produtoId, quantidade));
            Title = $"Compra #{_compraId}";
            Notice($"Compra #{_compraId} cadastrada.");
        }
        else
        {
            await Session.BancoAsync(db => db.AtualizarCompra(_compraId, clienteId, data));
            Notice("Cliente e data atualizados.");
        }
        LimparItem();
        await RefreshAsync();
    }

    private async Task SalvarItemAsync()
    {
        int produtoId = (_produto.SelectedItem as Produto)?.CodigoProduto ?? 0;
        int quantidade = Validacao.Inteiro(_quantidade.Text, "Quantidade");
        bool editing = _itemId > 0;
        await Session.BancoAsync(db => db.SalvarItem(_compraId, _itemId, produtoId, quantidade));
        LimparItem();
        await RefreshAsync();
        Notice(editing ? "Item atualizado. Total e estoque recalculados." : "Item adicionado. Total e estoque recalculados.");
    }

    private void LimparItem()
    {
        _itemId = 0;
        _produto.SelectedIndex = -1;
        _quantidade.Text = "";
        AtualizarModo();
    }

    private void AtualizarModo()
    {
        _saveItem.IsVisible = _compraId > 0;
        _cancelItem.IsVisible = _compraId > 0;
        _saveItem.Text = _itemId > 0 ? "Salvar alterações do item" : "Adicionar item";
        _itemTitle.Text = _compraId == 0 ? "Primeiro item" : _itemId > 0 ? $"Editar item #{_itemId}" : "Novo item";
        _saveHeader.Text = _compraId == 0 ? "Salvar compra com primeiro item" : "Salvar cliente e data";
    }

    private void RenderItens(List<ItemResumo> itens)
    {
        _itens.Children.Clear();
        if (_compraId == 0) return;
        _itens.Children.Add(Ui.Text($"Itens da compra ({itens.Count})", 20, true));
        foreach (var item in itens)
        {
            var editar = Ui.Button("Editar item", async (_, _) => await RunAsync(async () =>
            {
                _itemId = item.CodigoItem;
                _produto.SelectedItem = ((List<Produto>)_produto.ItemsSource).FirstOrDefault(p => p.CodigoProduto == item.CodigoProduto);
                _quantidade.Text = item.Quantidade.ToString();
                AtualizarModo();
                await ((ScrollView)((Grid)Content!).Children[1]).ScrollToAsync(0, 0, true);
            }), secondary: true);
            var excluir = Ui.Button("Excluir item", async (_, _) => await RunAsync(async () =>
            {
                if (!await ConfirmAsync($"Remover {item.NomeProduto} da compra? A quantidade voltará ao estoque.")) return;
                await Session.BancoAsync(db => db.ExcluirItem(_compraId, item.CodigoItem));
                LimparItem();
                await RefreshAsync();
                Notice("Item excluído. Total e estoque recalculados.");
            }), danger: true);
            _itens.Children.Add(Ui.Card(Ui.Text(item.NomeProduto, 18, true),
                Ui.Hint($"Item #{item.CodigoItem} · Produto #{item.CodigoProduto}\n{item.Quantidade} × {Formato.Dinheiro(item.PrecoUnitario)}"),
                Ui.Text($"Subtotal: {Formato.Dinheiro(item.ValorParcial)}", 19, true), Ui.Actions(editar, excluir)));
        }
    }
}
