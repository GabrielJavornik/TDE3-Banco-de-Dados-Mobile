# TDE 3 — Banco de Dados Relacional com .NET MAUI

Aplicativo **Gestão de compras**, em C# e .NET MAUI, para **Android e Windows**, implementando as quatro entidades do modelo lógico do enunciado: **Cliente, Produto, Compra e ItemCompra**.

## Abrir e executar

1. Extraia a pasta inteira do ZIP.
2. Abra **TDE3.sln** no Visual Studio 2026 com o desenvolvimento de aplicativos .NET MAUI instalado.
3. Aguarde a restauração dos pacotes NuGet. A primeira restauração precisa de internet.
4. Defina **LojaMobile** como projeto de inicialização.
5. Selecione **Windows Machine**, um emulador Android ou um aparelho com depuração USB.
6. Execute com **F5**.

`Loja.Core` é a biblioteca do banco e das regras de negócio. `Loja.Verificacao` é um programa de verificações; nenhum dos dois deve ser selecionado como aplicativo de inicialização.

### Ambiente

- .NET SDK 10.0.403 ou patch compatível, definido em `global.json`.
- .NET MAUI Controls 10.0.110.
- sqlite-net-pcl 1.11.285 e SQLitePCLRaw.config.e_sqlite3 3.0.5, com a biblioteca nativa SQLite obtida pelas dependências do pacote.
- Android SDK e JDK para compilar/executar no Android.
- Somente `Platforms/Android` e `Platforms/Windows`; não há código de outras plataformas.

### Correção dos caminhos longos

**Mantenha `Directory.Build.props` junto da solução.** No Windows, os arquivos de compilação ficam em `%TEMP%\TDE3`, em uma subpasta própria para cada projeto/cópia. Isso evita repetir os erros de caminhos longos ocorridos no TDE anterior.

Após atualizar esse arquivo, feche e reabra a solução e use **Recompilar Solução**. Não é necessário mudar configurações de segurança do Windows. Para escolher outro local de compilação pela linha de comando, use `-p:Tde3BuildCacheRoot=C:\caminho\curto` em todos os comandos de restauração e compilação.

## Como usar

### 1. Clientes

No menu principal, abra **Clientes**. Preencha nome, RG e telefone e toque em **Salvar cliente**. A listagem permite pesquisar, editar e excluir.

- Nome: de 1 a 50 caracteres.
- RG: numérico, de 1 a 10 dígitos, maior que zero e sem duplicidade.
- Telefone: o campo permite somente números e limita a entrada a 14 caracteres, conforme o modelo `NVARCHAR(14)`. A validação aceita de 10 a 14 dígitos.

### 2. Produtos

Abra **Produtos** para cadastrar nome, tipo, preço e estoque. A listagem também oferece pesquisa, edição e exclusão.

- Nome e tipo: de 1 a 50 caracteres.
- Preço: maior que zero, com até duas casas decimais; aceita vírgula ou ponto, sem separadores de milhar.
- Estoque: inteiro maior ou igual a zero. Em uma edição, o campo representa a quantidade disponível atual.

### 3. Compras e itens

1. Cadastre um cliente e um produto com estoque.
2. Abra **Compras → Nova compra**.
3. Selecione cliente, data, produto e quantidade do primeiro item.
4. Toque em **Salvar compra com primeiro item**. A compra e o item são gravados na mesma transação.
5. Na própria página, adicione novos itens ou use **Editar item** e **Excluir item**.
6. Para editar o cliente ou a data, altere o cabeçalho e toque em **Salvar cliente e data**.
7. Para excluir a compra inteira, volte à lista de compras e toque em **Excluir**.

Uma compra sempre mantém pelo menos um item. Para remover seu último item, exclua a compra inteira. As exclusões pedem confirmação.

## Regras de integridade

- Clientes com compras e produtos presentes em itens não podem ser excluídos enquanto existirem esses vínculos.
- O total da compra é a soma dos valores parciais, calculados automaticamente. O usuário não digita totais inconsistentes.
- Ao adicionar ou aumentar itens, a quantidade é abatida do estoque.
- Ao diminuir ou excluir itens, a quantidade retorna ao estoque.
- Trocar o produto de um item devolve o estoque do produto anterior e abate o novo.
- Excluir uma compra devolve as quantidades e remove seus itens por chave estrangeira com `ON DELETE CASCADE`.
- Alterar o preço no catálogo não muda compras anteriores. Editar somente a quantidade de um item preserva seu preço unitário original; trocar o produto utiliza o preço atual do novo produto.
- Operações em compra, itens, totais e estoque usam transações: uma falha desfaz todas as alterações da operação.
- Datas devem estar entre 01/01/1900 e o dia atual; quantidade deve ser de 1 a 1.000.000.
- Limites monetários: preço unitário até R$ 99.999.999,99; item e total de compra até R$ 9.999.999.999,99.

## Modelo e armazenamento

| Tabela | Campos do modelo lógico |
|---|---|
| Cliente | CodigoCliente (PK), Nome, RG, Telefone |
| Produto | CodigoProduto (PK), NomeProduto, Tipo, Preco, QtdEstoque |
| Compra | CodigoCompra (PK), DataCompra, ValorTotal, CodigoCliente (FK) |
| ItemCompra | CodigoItem (PK), CodigoProduto (FK), CodigoCompra (FK), Quantidade, ValorParcial |

As chaves primárias são geradas automaticamente. As relações são Cliente → Compras, Compra → Itens e Produto → Itens.

SQLite não possui tipos `MONEY`, `NVARCHAR(50)` ou `DATE` com as mesmas regras de outros bancos. Nesta implementação:

- Os campos monetários são `INTEGER` em **centavos**, para evitar erros de ponto flutuante. R$ 10,10 corresponde a `1010` no banco.
- As datas são `TEXT` no formato `yyyy-MM-dd`, exibidas como `dd/MM/yyyy`.
- Textos têm os limites do modelo verificados no código e por restrições `CHECK`.
- RG é `INTEGER` de 64 bits para comportar números de até dez dígitos; por ser numérico, zeros à esquerda não são preservados.
- Chaves estrangeiras são ativadas explicitamente em cada conexão da aplicação, com índices para as relações.

O arquivo `tde3-loja.db3` é criado automaticamente na pasta de dados privados do aplicativo, usando `FileSystem.AppDataDirectory`. Ele permanece ao fechar e reabrir. **A pasta temporária de compilação não é o local de armazenamento dos cadastros.**

O aplicativo inicia vazio. Não utiliza dados pessoais reais nem insere dados de demonstração automaticamente. Não precisa de internet para os cadastros ou cálculos.

## Organização do código

- `LojaMobile/Pages`: menu principal, clientes, produtos, compras e detalhe de compra/itens. Interfaces feitas com controles nativos MAUI em C#.
- `LojaMobile/LojaSession.cs`: executa o acesso ao banco fora da thread da interface.
- `Loja.Core/Modelos.cs`: classes que representam as entidades e consultas relacionais.
- `Loja.Core/Validacao.cs`: validações executadas antes das consultas/gravações de cada operação.
- `Loja.Core/LojaStore.cs`: CRUD, transações, cálculos e regras de estoque.
- `Loja.Core/Esquema.cs`: criação de tabelas, índices e chaves estrangeiras.
- `Loja.Verificacao`: testes de integração usando um banco SQLite exclusivo de teste.

## Verificar o banco

Na pasta da solução:

```powershell
dotnet run --project Loja.Verificacao/Loja.Verificacao.csproj
```

As verificações cobrem CRUD nas quatro tabelas, validação de entradas, valores em centavos, chaves estrangeiras, restrições de exclusão, atualização do estoque, rollback de falhas e persistência ao reabrir o banco. O banco de teste é separado dos dados do aplicativo.

### Roteiro manual para apresentação

1. Cadastre o cliente `Cliente de Teste`, RG `1234567890`, telefone `54999991234`.
2. Cadastre `Caderno`, tipo `Papelaria`, preço `10,10`, estoque `20`.
3. Cadastre `Lápis`, tipo `Papelaria`, preço `0,10`, estoque `100`.
4. Crie uma compra com dois cadernos: total **R$ 20,20**, estoque de cadernos **18**.
5. Adicione três lápis: total **R$ 20,50**, estoque de lápis **97**.
6. Edite o item de cadernos para três unidades: total **R$ 30,60**, estoque de cadernos **17**.
7. Tente comprar mais unidades que o estoque: deve aparecer uma validação, mantendo os dados anteriores.
8. Tente excluir o cliente ou o produto vinculado: a aplicação deve explicar o impedimento.
9. Exclua o item de lápis: o total passa para **R$ 30,30**, estoque de lápis volta a **100**.
10. Exclua a compra inteira: o estoque de cadernos volta a **20** e seus itens são removidos.
11. Edite e exclua os cadastros agora sem dependências.
12. Cadastre novamente e feche/reabra o aplicativo para conferir persistência.

## Compilação por linha de comando

```powershell
# Windows
dotnet build LojaMobile/LojaMobile.csproj -f net10.0-windows10.0.19041.0

# Android ARM64: APK de depuração com os assemblies incorporados
dotnet build LojaMobile/LojaMobile.csproj -f net10.0-android -r android-arm64 -p:AndroidBuildApplicationPackage=true -p:AndroidPackageFormats=apk -p:EmbedAssembliesIntoApk=true
```

## Referências técnicas

- [sqlite-net — biblioteca utilizada](https://github.com/praeclarum/sqlite-net)
- [sqlite-net-pcl 1.11.285](https://www.nuget.org/packages/sqlite-net-pcl/1.11.285)
- [Suporte a chaves estrangeiras do SQLite](https://www.sqlite.org/foreignkeys.html)
