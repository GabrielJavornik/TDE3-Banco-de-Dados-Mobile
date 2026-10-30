namespace LojaMobile.Pages;

public sealed class HomePage : BasePage
{
    private readonly Label _counts = Ui.Text("Carregando seus cadastros…", 16, true);

    public HomePage(LojaSession session) : base(session, "Gestão de compras", "TDE 3 · Clientes, produtos e compras em um só lugar.")
    {
        Body.Children.Add(Ui.Card(Ui.Text("Visão geral", 19, true), _counts));
        Body.Children.Add(Ui.Card(Ui.Text("Clientes", 21, true), Ui.Hint("Cadastre e consulte clientes, RG e telefone."),
            Ui.Button("Abrir clientes", async (_, _) => await RunAsync(() => Navigation.PushAsync(new ClientesPage(Session))))));
        Body.Children.Add(Ui.Card(Ui.Text("Produtos", 21, true), Ui.Hint("Organize produtos, preços e quantidades em estoque."),
            Ui.Button("Abrir produtos", async (_, _) => await RunAsync(() => Navigation.PushAsync(new ProdutosPage(Session))))));
        Body.Children.Add(Ui.Card(Ui.Text("Compras", 21, true), Ui.Hint("Registre compras, gerencie seus itens e acompanhe os totais."),
            Ui.Button("Abrir compras", async (_, _) => await RunAsync(() => Navigation.PushAsync(new ComprasPage(Session))))));
    }

    protected override async Task RefreshAsync()
    {
        var dados = await Session.BancoAsync(db => db.Resumo());
        _counts.Text = $"{dados.Clientes} clientes  ·  {dados.Produtos} produtos\n{dados.Compras} compras  ·  {dados.Itens} itens";
    }
}
