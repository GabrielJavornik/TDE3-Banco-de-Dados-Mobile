using Loja.Core;

namespace LojaMobile.Pages;

public sealed class ComprasPage : BasePage
{
    private List<CompraResumo> _compras = [];
    private readonly SearchBar _search = new() { Placeholder = "Buscar por cliente ou número da compra", AutomationId = "BuscarCompras" };
    private readonly VerticalStackLayout _list = new() { Spacing = 12 };

    public ComprasPage(LojaSession session) : base(session, "Compras", "Consulte compras e gerencie seus itens e valores.")
    {
        Body.Children.Add(Ui.Button("Nova compra", async (_, _) => await RunAsync(() => Navigation.PushAsync(new CompraPage(Session)))));
        Body.Children.Add(_search);
        Body.Children.Add(_list);
        _search.TextChanged += (_, _) => Render();
    }

    protected override async Task RefreshAsync() { _compras = await Session.BancoAsync(db => db.Compras()); Render(); }

    private void Render()
    {
        _list.Children.Clear();
        string busca = _search.Text?.Trim() ?? "";
        var filtradas = _compras.Where(c => $"{c.CodigoCompra} {c.ClienteNome}".Contains(busca, StringComparison.OrdinalIgnoreCase)).ToList();
        _list.Children.Add(Ui.Hint($"{filtradas.Count} compra(s) encontrada(s)"));
        foreach (var compra in filtradas)
        {
            var abrir = Ui.Button("Abrir / editar", async (_, _) => await RunAsync(() => Navigation.PushAsync(new CompraPage(Session, compra.CodigoCompra))));
            var excluir = Ui.Button("Excluir", async (_, _) => await RunAsync(async () =>
            {
                if (!await ConfirmAsync($"Excluir a compra #{compra.CodigoCompra} e seus itens? As quantidades voltarão ao estoque.")) return;
                await Session.BancoAsync(db => db.ExcluirCompra(compra.CodigoCompra));
                await RefreshAsync();
                Notice("Compra excluída e estoque restabelecido.");
            }), danger: true);
            _list.Children.Add(Ui.Card(Ui.Text($"Compra #{compra.CodigoCompra}", 18, true), Ui.Text(compra.ClienteNome),
                Ui.Hint($"{Formato.Data(compra.DataCompra)} · {compra.TotalItens} item(ns)"),
                Ui.Text(Formato.Dinheiro(compra.ValorTotal), 23, true), Ui.Actions(abrir, excluir)));
        }
        if (filtradas.Count == 0) _list.Children.Add(Ui.Hint("Antes de uma nova compra, cadastre um cliente e um produto com estoque."));
    }
}
