using Loja.Core;

namespace LojaMobile.Pages;

public sealed class ClientesPage : BasePage
{
    private int _editingId;
    private List<Cliente> _clientes = [];
    private readonly Entry _nome = Ui.Field("Nome completo", "ClienteNome");
    private readonly Entry _rg = Ui.Field("RG: somente números", "ClienteRG", Keyboard.Numeric);
    private readonly Entry _telefone = Ui.Field("Telefone", "ClienteTelefone", Keyboard.Numeric);
    private readonly Label _formTitle = Ui.Text("Novo cliente", 19, true);
    private readonly SearchBar _search = new() { Placeholder = "Buscar por nome, RG ou telefone", AutomationId = "BuscarClientes" };
    private readonly VerticalStackLayout _list = new() { Spacing = 12 };

    public ClientesPage(LojaSession session) : base(session, "Clientes", "Cadastre, consulte, edite e exclua os clientes.")
    {
        _nome.MaxLength = 50;
        _rg.MaxLength = 10;
        _telefone.MaxLength = 14;
        _telefone.TextChanged += OnTelefoneTextChanged;
        Body.Children.Add(Ui.Card(_formTitle, Ui.Labeled("Nome · até 50 caracteres", _nome),
            Ui.Labeled("RG · até 10 dígitos", _rg), Ui.Labeled("Telefone", _telefone),
            Ui.Button("Salvar cliente", async (_, _) => await RunAsync(SalvarAsync)),
            Ui.Button("Limpar / cancelar edição", (_, _) => Limpar(), secondary: true)));
        Body.Children.Add(_search);
        Body.Children.Add(_list);
        _search.TextChanged += (_, _) => Render();
    }

    private void OnTelefoneTextChanged(object? sender, TextChangedEventArgs e)
    {
        string digitos = new((e.NewTextValue ?? "").Where(char.IsAsciiDigit).Take(14).ToArray());
        if (_telefone.Text != digitos) _telefone.Text = digitos;
    }

    protected override async Task RefreshAsync()
    {
        _clientes = await Session.BancoAsync(db => db.Clientes());
        Render();
    }

    private async Task SalvarAsync()
    {
        int id = _editingId;
        string nome = _nome.Text ?? "", rg = _rg.Text ?? "", telefone = _telefone.Text ?? "";
        await Session.BancoAsync(db => db.SalvarCliente(id, nome, rg, telefone));
        Limpar();
        await RefreshAsync();
        Notice(id == 0 ? "Cliente cadastrado." : "Cliente atualizado.");
    }

    private void Limpar()
    {
        _editingId = 0;
        _nome.Text = _rg.Text = _telefone.Text = "";
        _formTitle.Text = "Novo cliente";
    }

    private void Render()
    {
        _list.Children.Clear();
        string busca = _search.Text?.Trim() ?? "";
        var filtrados = _clientes.Where(c => $"{c.Nome} {c.RG} {c.Telefone}".Contains(busca, StringComparison.OrdinalIgnoreCase)).ToList();
        _list.Children.Add(Ui.Hint($"{filtrados.Count} cliente(s) encontrado(s)"));
        foreach (var cliente in filtrados)
        {
            var editar = Ui.Button("Editar", async (_, _) => await RunAsync(async () =>
            {
                _editingId = cliente.CodigoCliente;
                _nome.Text = cliente.Nome;
                _rg.Text = cliente.RG.ToString();
                _telefone.Text = cliente.Telefone;
                _formTitle.Text = $"Editar cliente #{cliente.CodigoCliente}";
                await ((ScrollView)((Grid)Content!).Children[1]).ScrollToAsync(0, 0, true);
            }), secondary: true);
            var excluir = Ui.Button("Excluir", async (_, _) => await RunAsync(async () =>
            {
                if (!await ConfirmAsync($"Excluir o cliente {cliente.Nome}?")) return;
                await Session.BancoAsync(db => db.ExcluirCliente(cliente.CodigoCliente));
                if (_editingId == cliente.CodigoCliente) Limpar();
                await RefreshAsync();
                Notice("Cliente excluído.");
            }), danger: true);
            _list.Children.Add(Ui.Card(Ui.Text(cliente.Nome, 18, true),
                Ui.Hint($"#{cliente.CodigoCliente} · RG {cliente.RG}\nTelefone: {cliente.Telefone}"), Ui.Actions(editar, excluir)));
        }
        if (filtrados.Count == 0) _list.Children.Add(Ui.Hint("Cadastre um cliente ou ajuste a busca."));
    }
}
