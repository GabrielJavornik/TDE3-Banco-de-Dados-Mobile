# Validação do TDE 3

## Resultados obtidos

- **Windows:** compilação concluída, zero erros e zero avisos.
- **Android ARM64:** compilação e geração do APK de depuração concluídas, zero erros e zero avisos. O APK incorpora os assemblies do aplicativo para teste sem o Visual Studio.
- **SQLite:** 72 verificações de integração passaram usando um arquivo de banco real e exclusivo de teste, incluindo a gravação de telefone com 14 caracteres.

## Cobertura das verificações

- Criação das quatro tabelas do modelo lógico.
- Cadastro, consulta, edição e exclusão de clientes, produtos, compras e itens.
- Validação de nomes, RG, telefone, preço, estoque, seleção de vínculos, data e quantidade.
- Preços e totais exatos em centavos.
- SQL parametrizado e restrições de chaves estrangeiras.
- Bloqueio de exclusão de clientes/produtos vinculados.
- Criação atômica de compra com o primeiro item.
- Atualização e devolução de estoque em alterações e exclusões.
- Preservação do preço original ao editar a quantidade de um item.
- Rollback de edição com estoque insuficiente.
- Bloqueio da alteração de itens pertencentes a outra compra.
- Exclusão em cascata dos itens de uma compra.
- Preservação dos dados, dos vínculos e do estoque ao reabrir o banco.

## Limites desta validação

Não havia emulador ou aparelho Android conectado ao concluir a implementação. A execução e a aparência no Android precisam ser conferidas no emulador/aparelho pelo roteiro do README. A ferramenta de captura da janela Windows não permitiu concluir a inspeção visual da interface; a compilação Windows e os testes da camada de dados foram concluídos.

O programa de verificações não usa nem modifica os cadastros do aplicativo. Ele cria um banco próprio dentro da pasta de saída dos testes.
