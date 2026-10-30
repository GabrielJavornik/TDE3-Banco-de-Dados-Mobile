using Loja.Core;
using SQLite;

int passaram = 0;
void Check(bool ok, string cenario)
{
    if (!ok) throw new Exception($"FALHOU: {cenario}");
    passaram++;
    Console.WriteLine($"OK: {cenario}");
}
void Rejeita(Action acao, string cenario)
{
    bool rejeitado = false;
    try { acao(); } catch (RegraNegocioException) { rejeitado = true; }
    Check(rejeitado, cenario);
}
void Constraint(Action acao, string cenario)
{
    bool rejeitado = false;
    try { acao(); } catch (SQLiteException) { rejeitado = true; }
    Check(rejeitado, cenario);
}

string pasta = Path.Combine(AppContext.BaseDirectory, "test-data", Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(pasta);
string caminho = Path.Combine(pasta, "loja.db3");
int compraPersistente;
using (var db = new LojaStore(caminho))
{
    Check(db.Resumo() == new ResumoBanco(0, 0, 0, 0), "Banco inicia com as quatro tabelas vazias");
    foreach (string nome in new[] { "", " ", new string('x', 51) })
        Rejeita(() => db.SalvarCliente(0, nome, "123", "54999991234"), "Nome do cliente inválido");
    foreach (string rg in new[] { "", "0", "-1", "abc", "12345678901", "1.2" })
        Rejeita(() => db.SalvarCliente(0, "Cliente", rg, "54999991234"), $"RG inválido: {rg}");
    foreach (string telefone in new[] { "", "123", "54999991234abc", "123456789012345" })
        Rejeita(() => db.SalvarCliente(0, "Cliente", "123", telefone), "Telefone inválido");
    Check(db.Resumo().Clientes == 0, "Validações não inserem clientes");
    int c1 = db.SalvarCliente(0, " Cliente Um ", "1234567890", "(54) 99999-1234");
    Check(db.ObterCliente(c1).Nome == "Cliente Um", "Criar e consultar cliente com nome normalizado");
    Check(db.ObterCliente(c1).Telefone == "54999991234", "Telefone é normalizado em dígitos");
    db.SalvarCliente(c1, "Cliente Um", "1234567890", "12345678901234");
    Check(db.ObterCliente(c1).Telefone == "12345678901234", "Telefone com 14 caracteres é aceito e preservado no banco");
    Check(db.ObterCliente(c1).RG == 1234567890, "RG numérico preservado");
    Rejeita(() => db.SalvarCliente(0, "Duplicado", "1234567890", "54999991234"), "RG duplicado bloqueado");
    db.SalvarCliente(c1, "Cliente Editado", "9999999999", "5433211234");
    Check(db.ObterCliente(c1).Nome == "Cliente Editado" && db.ObterCliente(c1).RG == 9999999999, "Atualizar cliente e RG de dez dígitos");
    int c2 = db.SalvarCliente(0, "Ana'); DROP TABLE Cliente;--", "2", "54999991234");
    Check(db.Clientes().Count == 2, "SQL parametrizado preserva texto e tabela");

    foreach (string preco in new[] { "", "-1", "0", "abc", "1,234", "1.000,00", "NaN", "9999999999999999999999999999" })
        Rejeita(() => db.SalvarProduto(0, "Produto", "Tipo", preco, "10"), $"Preço inválido: {preco}");
    Rejeita(() => db.SalvarProduto(0, "Produto", "", "10", "10"), "Tipo obrigatório");
    foreach (string estoque in new[] { "-1", "1,5", "abc", "2147483648" })
        Rejeita(() => db.SalvarProduto(0, "Produto", "Tipo", "10", estoque), "Estoque inválido");
    int p1 = db.SalvarProduto(0, "Caderno", "Papelaria", "10,10", "20");
    int p2 = db.SalvarProduto(0, "Lápis", "Papelaria", "0.10", "100");
    Check(db.Produtos().Count == 2 && db.ObterProduto(p1).Preco == 1010, "Criar e consultar produtos com preço em centavos");
    int esgotado = db.SalvarProduto(0, "Sem estoque", "Teste", "1", "0");
    Rejeita(() => db.CriarCompra(c1, DateTime.Today, esgotado, 1), "Estoque insuficiente bloqueia compra");
    Check(db.Resumo().Compras == 0 && db.Resumo().Itens == 0, "Falha no primeiro item desfaz também o cabeçalho da compra");
    Rejeita(() => db.CriarCompra(0, DateTime.Today, p1, 1), "Cliente obrigatório");
    Rejeita(() => db.CriarCompra(c1, DateTime.Today.AddDays(1), p1, 1), "Data futura bloqueada");
    Rejeita(() => db.CriarCompra(c1, DateTime.Today, p1, 0), "Quantidade zero bloqueada");
    Rejeita(() => db.CriarCompra(c1, DateTime.Today, 99999, 1), "Produto inexistente bloqueado");
    int compra = db.CriarCompra(c1, DateTime.Today, p1, 2);
    int i1 = db.Itens(compra).Single().CodigoItem;
    Check(db.ObterCompra(compra).ValorTotal == 2020 && db.ObterProduto(p1).QtdEstoque == 18, "Compra, primeiro item, total e estoque gravados juntos");
    int i2 = db.SalvarItem(compra, 0, p2, 3);
    Check(db.Itens(compra).Count == 2 && db.ObterCompra(compra).ValorTotal == 2050, "Adicionar e consultar item de compra");
    Check(db.Itens(compra).Single(i => i.CodigoItem == i2).ValorParcial == 30, "0,10 vezes 3 sem arredondamento binário");
    Check(db.Compras().Single().ClienteNome == "Cliente Editado" && db.Compras().Single().TotalItens == 2, "Consulta relacional traz cliente e itens");
    Rejeita(() => db.ExcluirCliente(c1), "Cliente com compra não pode ser excluído");
    Rejeita(() => db.ExcluirProduto(p1), "Produto com item não pode ser excluído");
    db.SalvarItem(compra, i1, p1, 3);
    Check(db.ObterCompra(compra).ValorTotal == 3060 && db.ObterProduto(p1).QtdEstoque == 17, "Editar quantidade recalcula subtotal, total e estoque");
    db.SalvarProduto(p1, "Caderno Novo", "Escolar", "15,00", "17");
    Check(db.ObterProduto(p1).Preco == 1500 && db.ObterProduto(p1).Tipo == "Escolar", "Atualizar produto");
    Check(db.Itens(compra).Single(i => i.CodigoItem == i1).ValorParcial == 3030, "Alteração no catálogo não muda compra anterior");
    db.SalvarItem(compra, i1, p1, 4);
    Check(db.Itens(compra).Single(i => i.CodigoItem == i1).ValorParcial == 4040, "Editar quantidade preserva preço original do item");
    db.SalvarItem(compra, i1, p2, 5);
    Check(db.ObterProduto(p1).QtdEstoque == 20 && db.ObterProduto(p2).QtdEstoque == 92, "Trocar produto devolve estoque antigo e baixa o novo");
    Check(db.ObterCompra(compra).ValorTotal == 80, "Troca de produto usa novo preço e atualiza total");
    Rejeita(() => db.SalvarItem(compra, i1, p2, 1000), "Edição com estoque insuficiente bloqueada");
    Check(db.ObterProduto(p2).QtdEstoque == 92 && db.Itens(compra).Single(i => i.CodigoItem == i1).Quantidade == 5 && db.ObterCompra(compra).ValorTotal == 80,
        "Rollback preserva estoque, item e total após edição inválida");
    Rejeita(() => db.SalvarItem(compra, i1, p1, -1), "Quantidade negativa bloqueada");
    Rejeita(() => db.SalvarItem(compra, 99999, p1, 1), "Edição de item inexistente bloqueada");
    db.AtualizarCompra(compra, c2, DateTime.Today.AddDays(-1));
    Check(db.ObterCompra(compra).CodigoCliente == c2 && db.ObterCompra(compra).DataCompra == DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd"), "Editar cliente e data da compra");
    db.ExcluirCliente(c1);
    Check(db.Clientes().Count == 1, "Excluir cliente sem dependências");
    db.ExcluirItem(compra, i2);
    Check(db.Itens(compra).Count == 1 && db.ObterCompra(compra).ValorTotal == 50 && db.ObterProduto(p2).QtdEstoque == 95, "Excluir item devolve estoque e recalcula total");
    Rejeita(() => db.ExcluirItem(compra, i1), "Último item da compra não pode ser excluído isoladamente");
    int outra = db.CriarCompra(c2, DateTime.Today, p1, 1);
    int itemOutra = db.Itens(outra).Single().CodigoItem;
    Rejeita(() => db.SalvarItem(compra, itemOutra, p1, 1), "Item de outra compra não pode ser alterado");
    Rejeita(() => db.ExcluirItem(compra, itemOutra), "Item de outra compra não pode ser excluído");
    db.ExcluirCompra(outra);
    db.ExcluirCompra(compra);
    Check(db.Resumo().Compras == 0 && db.Resumo().Itens == 0, "Exclusão da compra remove itens por chave estrangeira");
    Check(db.ObterProduto(p1).QtdEstoque == 20 && db.ObterProduto(p2).QtdEstoque == 100, "Excluir compras devolve todas as quantidades ao estoque");

    using (var sql = new SQLiteConnection(caminho))
    {
        sql.Execute("PRAGMA foreign_keys = ON");
        Constraint(() => sql.Execute("INSERT INTO Compra(DataCompra, ValorTotal, CodigoCliente) VALUES('2026-01-01', 0, 99999)"), "Banco bloqueia compra órfã");
        Constraint(() => sql.Execute("INSERT INTO Produto(NomeProduto,Tipo,Preco,QtdEstoque) VALUES('Inválido','Teste',1,-1)"), "Banco bloqueia estoque negativo por CHECK");
        Check(sql.ExecuteScalar<int>("SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name IN ('Cliente','Produto','Compra','ItemCompra')") == 4, "Esquema contém as quatro entidades do enunciado");
    }
    db.ExcluirProduto(esgotado);
    db.ExcluirProduto(p1);
    Check(db.Produtos().Count == 1, "Excluir produto sem itens vinculados");
    compraPersistente = db.CriarCompra(c2, DateTime.Today, p2, 2);
}
using (var reaberto = new LojaStore(caminho))
{
    Check(reaberto.ObterCompra(compraPersistente).ValorTotal == 20 && reaberto.Itens(compraPersistente).Count == 1,
        "Dados e relacionamentos persistem ao reabrir o banco");
    Check(reaberto.ObterProduto(reaberto.Itens(compraPersistente)[0].CodigoProduto).QtdEstoque == 98, "Estoque também persiste");
}
Console.WriteLine($"\n{passaram} verificações de validação, CRUD, integridade e persistência passaram.");
Console.WriteLine($"Banco exclusivo de teste: {caminho}");
