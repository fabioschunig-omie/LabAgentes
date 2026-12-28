# Cadastrar despesas e listar as despesas de um mês

- **Classificação:** feature
- **Branch:** `feature/cadastro-de-despesas`
- **Situação:** concluída e validada pelo usuário em 2026-12-28; integrada na `main` local

## 1. Entendimento

A API passa a cadastrar despesas (descrição, valor, data e categoria) no SQLite e a listar as
de um mês. As categorias ficam em tabela própria e podem ser cadastradas, listadas, renomeadas
e excluídas. Categoria com despesas vinculadas não pode ser excluída.

Antes desta demanda a API só tinha `GET /saude`, em `src/Despesas.Api/Program.cs`, sem
persistência, camadas nem erros em `ProblemDetails`. Esta demanda cria essa base.

**Fora do escopo:**

- inativar categoria, consultar categoria por id e mover despesas de uma categoria para outra;
- editar, excluir ou consultar despesa por id;
- categorias iniciais, subcategorias e filtro por categoria;
- totais, relatórios e paginação;
- autenticação e múltiplos usuários;
- detecção de despesas duplicadas: dois POSTs iguais gravam duas;
- outras moedas, parcelamento, recorrência e interface gráfica.

## 2. Decisões tomadas

Todas respondidas pelo usuário em 2026-12-28. D1 a D20 são do plano; D21 a D23 surgiram na execução.

| Decisão | Escolha |
|---|---|
| D1 | Categoria em tabela, com cadastro próprio |
| D2 | Valor maior que zero, até 2 casas decimais; o resto é rejeitado, sem arredondar |
| D3 | Data futura permitida |
| D4 | EF Core, com `Microsoft.EntityFrameworkCore.Sqlite` |
| D5 | Migrations aplicadas ao iniciar, com `Microsoft.EntityFrameworkCore.Design` e a ferramenta local `dotnet-ef` |
| D6 | Um projeto em camadas: endpoint, serviço e repositório |
| D7 | Minimal API com validadores próprios e mensagens em português |
| D8 | `GET /despesas?mes=AAAA-MM`, obrigatório |
| D9 | Listagens em array simples |
| D10 | Despesas por data crescente; no mesmo dia, ordem de cadastro |
| D11 | Descrição obrigatória, sem espaços nas pontas, até 200 caracteres |
| D12 | `decimal` gravado como `TEXT`, padrão do EF Core |
| D13 | Cadastrar, listar, renomear e excluir categoria; exclusão recusada com 409 se houver despesas |
| D14 | POST com `categoriaId`; resposta com `categoria: { id, nome }` |
| D15 | Banco sem categorias iniciais |
| D16 | Nomes de categoria iguais ignorando maiúsculas e acentos |
| D17 | Categoria duplicada retorna 409 |
| D18 | Categoria inexistente no POST de despesa retorna 400 com erro em `categoriaId` |
| D19 | Nome de categoria obrigatório, sem espaços nas pontas, até 50 caracteres |
| D20 | Categorias em ordem alfabética, ignorando maiúsculas e acentos |
| D21 | Nome de categoria com caractere Unicode inválido (ex.: U+FFFE) retorna 400 com erro em `nome`. Decidida durante a execução: o caso retornava 500 e não estava no plano |
| D22 | Nome de categoria que fica vazio depois de normalizado (ex.: só U+0301, um acento solto) retorna 400 com erro em `nome`. Decidida após os testes |
| D23 | Limitação aceita da D2: valor com mais dígitos que a precisão do `decimal` (ex.: 29 casas) é arredondado na leitura do JSON, antes da validação, e pode ser aceito. Corrigir exigiria um conversor de JSON próprio |

O planejador havia recomendado, em D1, lista fixa no código; em D13, só cadastrar e listar; e,
em D6, organização por funcionalidade. O usuário escolheu as opções acima ciente dos trade-offs:
mais escopo em D1 e D13 e interfaces com uma só implementação em D6.

## 3. Critérios de aceite

`{X}` é o `id` de uma categoria "Alimentação" já cadastrada. Corpo base da despesa:

`{"descricao":"Almoço","valor":45.90,"data":"2026-12-10","categoriaId":{X}}`

### Cadastrar e listar categorias

- **CA1:** POST `/categorias` com `{"nome":"Alimentação"}` retorna 201, com `id` maior que zero e `nome` "Alimentação".
- **CA2:** em banco novo, GET `/categorias` retorna 200 e `[]`.
- **CA3:** cadastradas "Transporte", "Água" e "alimentação", nessa ordem, GET `/categorias` retorna "Água", "alimentação", "Transporte".
- **CA4:** POST com `nome` ausente, `""` ou `"   "` retorna 400 com erro em `nome`. Com 50 caracteres retorna 201; com 51, retorna 400. `"  Lazer  "` é devolvido como `"Lazer"`.
- **CA5:** com "Saúde" cadastrada, POST de "Saúde", "SAÚDE", "saude" ou " Saúde " retorna 409, e a listagem continua com uma só.

### Renomear categoria

- **CA6:** PUT `/categorias/{X}` com `{"nome":"  Mercado  "}` retorna 200 com o mesmo `id` e `nome` "Mercado". GET `/categorias` mostra "Mercado" e não mostra "Alimentação".
- **CA7:** PUT com `nome` ausente, `""`, `"   "` ou de 51 caracteres retorna 400 com erro em `nome`, e o nome atual não muda.
- **CA8:** PUT `/categorias/999999` com nome válido retorna 404.
- **CA9:** com "Lazer" e "Saúde" cadastradas, renomear "Lazer" para "saude" retorna 409, e as duas mantêm os nomes.
- **CA10:** renomear "Saude" para "Saúde", "SAUDE" ou o próprio "Saude" retorna 200 com o nome enviado.
- **CA11:** com uma despesa em `{X}`, após renomear para "Mercado", GET `/despesas` do mês mostra essa despesa com `categoria` igual a `{ "id": {X}, "nome": "Mercado" }`.

### Excluir categoria

- **CA12:** DELETE `/categorias/{X}`, sem despesas vinculadas, retorna 204 sem corpo. A categoria sai da listagem, e repetir o DELETE retorna 404.
- **CA13:** DELETE `/categorias/999999` retorna 404.
- **CA14:** DELETE de categoria com despesa vinculada retorna 409. A categoria continua em GET `/categorias` e a despesa continua na listagem do mês.
- **CA15:** depois de excluir "Alimentação", cadastrar "alimentacao" retorna 201, e POST de despesa com o `id` excluído retorna 400 com erro em `categoriaId`.

### Cadastrar despesa

- **CA16:** POST `/despesas` com o corpo base retorna 201, com `id` maior que zero, `descricao`, `valor` e `data` enviados e `categoria` igual a `{ "id": {X}, "nome": "Alimentação" }`.
- **CA17:** após o CA16, GET `/despesas?mes=2026-12` retorna 200 e exatamente essa despesa, com os mesmos dados.
- **CA18:** `valor` 0, -1 ou 10.999 retorna 400 com erro em `valor`; 0.01 retorna 201.
- **CA19:** `descricao` ausente, `""` ou `"   "` retorna 400 com erro em `descricao`. Com 200 caracteres retorna 201; com 201, retorna 400. `"  Almoço  "` é devolvida como `"Almoço"`.
- **CA20:** `categoriaId` ausente, 0 ou 999999 retorna 400 com erro em `categoriaId`.
- **CA21:** `valor` ausente retorna 400 com erro em `valor`; `data` ausente, com erro em `data`.
- **CA22:** `data` "2026-02-30" ou "31/12/2026", `valor` "abc", `categoriaId` "abc" ou corpo vazio retorna 400. Erro por campo não é exigido, pois a falha ocorre na leitura do JSON.
- **CA23:** corpo `{}` retorna 400 com erros em `descricao`, `valor`, `data` e `categoriaId` na mesma resposta. `valor` -1 com `categoriaId` 999999 traz os dois erros.
- **CA24:** `data` "2099-01-15" retorna 201.
- **CA25:** após um POST rejeitado com data em 2026-12, GET `/despesas?mes=2026-12` retorna `[]`.
- **CA26:** se a categoria for excluída entre a verificação e a gravação da despesa, o POST retorna 400 com erro em `categoriaId`, e nenhuma despesa é gravada.

### Listar despesas

- **CA27:** com despesas em 2026-01-31, 2026-02-01, 2026-02-28 e 2026-03-01, `mes=2026-02` retorna só as de 01/02 e 28/02. Uma de 2028-02-29 aparece em `mes=2028-02`.
- **CA28:** com despesas em 2025-12-10 e 2026-12-10, `mes=2026-12` retorna só a de 2026.
- **CA29:** mês sem despesas retorna 200 e `[]`.
- **CA30:** cadastradas nos dias 20, 05 e 05 do mesmo mês, retornam 05 (primeira cadastrada), 05 (segunda), 20.
- **CA31:** `mes` ausente, vazio, `2026-13`, `2026-1` ou `12/2026` retorna 400 com erro em `mes`.
- **CA32:** `mes=9999-12` retorna 200, sem estouro de data.

### Geral

- **CA33:** todo 400, 404 e 409 acima usa `application/problem+json`, com `status` igual ao código HTTP.
- **CA34:** categorias e despesas continuam nas listagens depois de reiniciar a API.
- **CA35:** GET `/saude` continua retornando 200 com `status` "ok".
- **CA36:** POST `/categorias` e PUT `/categorias/{X}` com `nome` contendo U+FFFE retornam 400 com erro em `nome`, e nada é gravado ou alterado.
- **CA37:** POST `/categorias` e PUT `/categorias/{X}` com `nome` igual a `"\u0301"` ou `" \u0301 "` retornam 400 com erro em `nome`, e nada é gravado ou alterado. Nome com letra e acento combinante (`"Sau\u0301de"`) continua aceito.

## 4. Desenho

### Camadas

| Pasta em `src/Despesas.Api` | Namespace | Responsabilidade |
|---|---|---|
| `Dominio` | `Despesas.Api.Dominio` | Entidades e normalização do nome da categoria |
| `Aplicacao` | `Despesas.Api.Aplicacao` | Serviços, validação, interfaces de repositório e resultados. Não conhece HTTP, EF Core nem SQLite |
| `Infraestrutura` | `Despesas.Api.Infraestrutura` | `DbContext`, repositórios, migrations e tradução dos erros do banco |
| `Endpoints` | `Despesas.Api.Endpoints` | Rotas, formato das respostas e conversão de resultado em HTTP |

`Endpoints` e `Infraestrutura` dependem de `Aplicacao`, que depende de `Dominio`. O `Program.cs`
faz as ligações.

**Interfaces:** só as dos repositórios, que isolam o banco e permitem testar os serviços sem
ele. Os serviços são classes concretas, pois os endpoints são testados por HTTP. Não criar
repositório genérico, unidade de trabalho, mediador nem biblioteca de mapeamento.

```csharp
public interface ICategoriaRepositorio
{
    Task<IReadOnlyList<Categoria>> ListarAsync(CancellationToken ct);
    Task<Categoria?> ObterAsync(int id, CancellationToken ct);
    Task<ResultadoDaGravacao> AdicionarAsync(Categoria categoria, CancellationToken ct);
    Task<ResultadoDaGravacao> RenomearAsync(int id, string nome, CancellationToken ct);
    Task<ResultadoDaGravacao> ExcluirAsync(int id, CancellationToken ct);
}

public interface IDespesaRepositorio
{
    Task<ResultadoDaGravacao> AdicionarAsync(Despesa despesa, CancellationToken ct);
    Task<IReadOnlyList<Despesa>> ListarPorPeriodoAsync(DateOnly inicio, DateOnly fim, CancellationToken ct);
}

public enum ResultadoDaGravacao
{
    Sucesso, NaoEncontrado, NomeDuplicado, CategoriaEmUso, CategoriaInexistente
}
```

### Comunicação entre as camadas

1. O repositório captura só os erros de banco previstos e devolve `ResultadoDaGravacao`. Qualquer outra exceção segue adiante e vira 500.
2. O serviço devolve `Resultado` ou `Resultado<T>`, que acrescenta `Valor`. Casos esperados não usam exceção.
3. O endpoint trata o sucesso. Para o resto, chama um único conversor.

| `Situacao` | Dados que leva | HTTP |
|---|---|---|
| `Sucesso` | `Valor`, quando houver | 200, 201 ou 204, conforme o endpoint |
| `Invalido` | `Erros`: campo e mensagens | 400, `ValidationProblem` |
| `NaoEncontrado` | `Mensagem` | 404, `Problem` |
| `Conflito` | `Mensagem` | 409, `Problem` |

### Regras garantidas pelo banco

As regras de unicidade e de categoria em uso **não têm consulta prévia**: o banco decide, o que
evita falhas entre requisições simultâneas.

| Caso | Garantia | Código estendido esperado | Retorno do repositório | HTTP |
|---|---|---|---|---|
| Cadastrar ou renomear com nome repetido | Índice único em `NomeNormalizado` | 2067 (`CONSTRAINT_UNIQUE`) | `NomeDuplicado` | 409 |
| Excluir categoria em uso | Chave estrangeira com `ON DELETE RESTRICT` | 1811 (`CONSTRAINT_TRIGGER`), confirmado por teste | `CategoriaEmUso` | 409 |
| Gravar despesa com categoria recém-excluída | A mesma chave estrangeira | 787 (`CONSTRAINT_FOREIGNKEY`), confirmado por teste | `CategoriaInexistente` | 400 em `categoriaId` |

O SQLite executa `RESTRICT` como um gatilho interno, daí o 1811. Por segurança,
787 e 1811 são tratados como violação de chave estrangeira. Isso é seguro porque o esquema não
tem outros gatilhos. O significado vem da operação: na exclusão, "em uso"; na inclusão,
"inexistente".

## 5. Passos

**1. Pacotes e ferramenta**

- Em `src/Despesas.Api/Despesas.Api.csproj`, incluir `Microsoft.EntityFrameworkCore.Sqlite` e `Microsoft.EntityFrameworkCore.Design`, este com `PrivateAssets="all"`.
- Versão 10.0.16, a confirmar no nuget.org. Se não existir, usar a 10.0.x estável mais recente.
- Rodar `./dotnet.cmd new tool-manifest` e `./dotnet.cmd tool install dotnet-ef --version <mesma do EF>`. O manifesto entra no git.
- O projeto de testes não recebe pacote novo.

**2. Configuração**

- `appsettings.json`: `"ConnectionStrings": { "Despesas": "Data Source=despesas.db;Foreign Keys=True" }`. A opção explícita evita depender do padrão da biblioteca nativa.
- `.gitignore`: incluir `*.db`, `*.db-shm` e `*.db-wal`.

**3. `Dominio`**

- `Categoria.cs`: `Id` (int), `Nome` e `NomeNormalizado`. O construtor recebe o nome e preenche os dois.
- `Categoria.NormalizarNome(string)`: `Trim`, decompor com `NormalizationForm.FormD`, descartar os caracteres `NonSpacingMark` e aplicar `ToUpperInvariant`. É o único lugar com essa regra.
- `Despesa.cs`: `Id` (int), `Descricao`, `Valor` (`decimal`), `Data` (`DateOnly`), `CategoriaId` e `Categoria`. O construtor recebe a `Categoria`.
- As duas entidades têm construtor privado sem parâmetros, para o EF Core.

**4. `Aplicacao`**

- `ICategoriaRepositorio.cs`, `IDespesaRepositorio.cs` e `ResultadoDaGravacao.cs`, como na seção 4.
- `Resultado.cs`: `Situacao`, `Resultado` e `Resultado<T>`.
- `DadosDaCategoria.cs` (`string? Nome`) e `DadosDaDespesa.cs` (`string? Descricao`, `decimal? Valor`, `DateOnly? Data`, `int? CategoriaId`). São lidos direto do JSON e entregues ao serviço. Os campos são anuláveis para que a ausência gere erro de validação.
- `ValidadorDeCategoria.cs` e `ValidadorDeDespesa.cs`: funções puras que devolvem os erros por campo, com chaves iguais às do JSON. O primeiro serve ao cadastro e à renomeação.
- `CategoriaServico.cs`: listar, cadastrar, renomear e excluir. Valida antes de acessar o banco; portanto, nome inválido com id inexistente retorna 400.
- `DespesaServico.cs`:
  - Cadastrar: validar o formato; se `categoriaId` foi informado, buscar a categoria e acrescentar o erro se não existir; só então responder, com todos os erros juntos. Se a gravação devolver `CategoriaInexistente`, retornar o mesmo erro.
  - Listar: receber `mes` como `string?` e ler com `DateOnly.TryParseExact(mes, "yyyy-MM", CultureInfo.InvariantCulture, ...)`. Calcular o último dia com `DateTime.DaysInMonth`. Não usar `AddMonths(1)`, que estoura em 9999-12.

**5. `Infraestrutura`**

- `DespesasDbContext.cs`: os dois `DbSet`, índice único em `NomeNormalizado` e chave estrangeira obrigatória com `DeleteBehavior.Restrict`.
- `ErrosDoSqlite.cs`: identifica nome duplicado (2067) e violação de chave estrangeira (787 ou 1811). Aceita `SqliteException` direta ou dentro de `DbUpdateException`.
- `CategoriaRepositorio.cs`:
  - `ListarAsync` ordena por `NomeNormalizado`.
  - `ObterAsync` mantém o rastreamento do EF Core. Sem ele, gravar a despesa tentaria inserir a categoria de novo.
  - `RenomearAsync` usa `ExecuteUpdateAsync`, alterando `Nome` e `NomeNormalizado` juntos. Zero linhas significa `NaoEncontrado`.
  - `ExcluirAsync` usa `ExecuteDeleteAsync`. Zero linhas significa `NaoEncontrado`.
  - Essas duas operações são um único comando e evitam `DbUpdateConcurrencyException` se outra requisição excluir a categoria. Elas lançam `SqliteException` direta, enquanto `SaveChangesAsync` lança `DbUpdateException`.
- `DespesaRepositorio.cs`: inclusão com `SaveChangesAsync`; listagem com `Include` da categoria, `AsNoTracking`, período inclusivo e ordem por `Data` e `Id`.

**6. `Endpoints`**

- `CategoriasEndpoints.cs` (`MapCategorias`): GET e POST em `/categorias`; PUT e DELETE em `/categorias/{id:int}`.
- `DespesasEndpoints.cs` (`MapDespesas`): GET e POST em `/despesas`.
- `CategoriaResposta.cs` e `DespesaResposta.cs`: não expor as entidades nem `NomeNormalizado`.
- `ResultadoHttp.cs`: conversor de `Resultado` para 400, 404 e 409, com textos em português.
- POST retorna 201 sem `Location`, pois não há consulta por id.
- Declarar os retornos com `Produces`, `ProducesValidationProblem` e `ProducesProblem`, para o OpenAPI.

**7. `Program.cs`**

- Registrar o `DbContext`, lendo a connection string de `IConfiguration` dentro do callback do `AddDbContext`, para que os testes possam substituí-la.
- Registrar repositórios e serviços como `Scoped`.
- Registrar `AddProblemDetails()`, `UseExceptionHandler()` e `UseStatusCodePages()`.
- Definir `RouteHandlerOptions.ThrowOnBadRequest = false`. Em Development, ambiente também usado pelo `WebApplicationFactory`, o padrão é lançar exceção com JSON inválido, e o CA22 poderia retornar 500.
- Aplicar as migrations entre `Build()` e `Run()` e chamar `MapCategorias()` e `MapDespesas()`.

**8. Migration**

- `./dotnet.cmd tool run dotnet-ef migrations add CriaCategoriasEDespesas --project src/Despesas.Api --output-dir Infraestrutura/Migracoes`
- Conferir no arquivo gerado as duas tabelas, o índice único e a chave estrangeira com `ReferentialAction.Restrict`.

**9. Infraestrutura de testes** (desenvolvedor, porque um teste existente depende dela)

- Criar `tests/Despesas.Testes/Integracao/FabricaApi.cs`, derivada de `WebApplicationFactory<Program>`. Usar `Data Source=<guid>;Mode=Memory;Cache=Shared;Foreign Keys=True`, definido com `UseSetting("ConnectionStrings:Despesas", ...)`, e manter uma conexão aberta enquanto a fábrica existir.
- Alterar `tests/Despesas.Testes/Integracao/SaudeEndpointTestes.cs` para usar `FabricaApi`. Com a fábrica anterior, ele criaria um arquivo de banco real.

**10. Exemplos:** incluir as seis operações em `src/Despesas.Api/Despesas.Api.http`.

**11. Orquestrador:** registrar as camadas no `CLAUDE.md`. O hook `guardar-papeis.ps1` impede os
subagentes de editar o `CLAUDE.md` e `docs/demandas/`.

## 6. Estratégia de testes

**Unitários** (`tests/Despesas.Testes/Unitarios/`)

- `CategoriaTestes.cs`: normalização de "Saúde", "SAÚDE", "saude" e " Saúde ".
- `ValidadorDeCategoriaTestes.cs` e `ValidadorDeDespesaTestes.cs`: limites de CA4, CA18, CA19 e CA21.
- `CategoriaServicoTestes.cs` e `DespesaServicoTestes.cs`, com repositórios falsos escritos à mão: cada `ResultadoDaGravacao` vira a `Situacao` correta, e dados inválidos não chegam ao repositório.

**Integração** (`tests/Despesas.Testes/Integracao/`)

- `CategoriasEndpointsTestes.cs`: CA1 a CA15.
- `DespesasEndpointsTestes.cs`: CA16 a CA32.
  - Para o CA26, substituir `ICategoriaRepositorio` com `ConfigureTestServices` por uma versão que obtém a categoria e a exclui por outra conexão antes de devolvê-la. Assim o teste não depende de tempo.
- `ErrosDoSqliteTestes.cs`: provocar no banco os três casos da seção 4 e verificar os códigos 2067, 1811 e 787.
  - Se um caso de chave estrangeira devolver o outro código do par, corrigir o valor esperado no teste e registrar aqui. Isso não é defeito, pois a produção aceita os dois. Um código fora do par é defeito.
- `SaudeEndpointTestes.cs`: CA35.
- O CA33 é verificado em todos os testes de erro.
- Criar uma `FabricaApi` por teste nos testes novos. Usar sempre o `id` devolvido pela API e comparar valores como `decimal`.

**Manual**

1. Rodar `./dotnet.cmd run --project src/Despesas.Api` e executar o `.http`: cadastrar categoria e despesa, renomear, tentar excluir a categoria em uso e excluir uma sem uso.
2. Encerrar, iniciar de novo e repetir as listagens (CA34).
3. Conferir com `git status` que `despesas.db` não aparece.
4. Encerrar a API.

## 7. Riscos

| Risco | Como perceber e tratar |
|---|---|
| Sem acesso ao nuget.org, ou comandos fora da lista de permissões (só `build` e `test` do `dotnet.cmd` estão liberados) | O passo 1 falha ou pede autorização. Não contornar: levar ao usuário |
| `dotnet-ef` pode chamar o `dotnet` do PATH, que não tem SDK (hipótese) | O passo 8 falha com "No .NET SDKs were found". Incluir `%LOCALAPPDATA%\Microsoft\dotnet` no PATH só naquela sessão |
| Violação do banco não reconhecida vira 500 | CA5, CA9, CA14 ou CA26 falha. Conferir o código e o tipo da exceção em `ErrosDoSqlite` |
| Chave estrangeira desligada na conexão: categoria em uso seria excluída | CA14 falha com 204. Conferir `Foreign Keys=True` |
| Gatilho criado no futuro também produziria 1811 e seria lido como categoria em uso | Rever `ErrosDoSqlite` se o esquema ganhar gatilhos |
| 409 esperado aparece no log como erro de comando do EF Core | Ruído conhecido. Não suprimir nesta demanda |
| Regra de normalização mudar depois de haver dados | Nomes antigos ficam com a chave desatualizada. Exigiria recalcular a coluna |
| Modelo alterado sem nova migration | A API falha ao iniciar, com aviso de mudanças pendentes, e os testes de integração quebram |
| Banco criado em outra pasta, pois o caminho relativo depende do diretório de execução | Listagens vazias após reiniciar por outro meio. Conferir no CA34 onde o arquivo foi criado |
| Banco em memória some se a conexão da fábrica fechar | Testes falham com "no such table" |
| Alerta de vulnerabilidade em dependência nativa do SQLite (a auditoria NuGet está ativa) | Aviso NU190x no build. Relatar, sem suprimir |
| Erros de leitura do JSON saem com título em inglês ("Bad Request") | Visível no CA22. Aceito neste plano; traduzir exige personalizar o `ProblemDetails` |

## 8. Resultado

Os passos do plano foram implementados, e os 37 critérios de aceite têm teste automatizado.

- **Testes:** 168 aprovados, 0 falhas, 0 ignorados. Build sem avisos, inclusive NU190x.
- **Revisão:** aprovada em duas passagens, sem apontamentos bloqueantes.
- **Conferência com a API real** (`dotnet run`, feita antes da correção da D22, que depois foi
  testada por HTTP só na suíte): cadastro, renomeação, exclusão, listagens e reinício com os
  dados mantidos.
- **Validação do usuário** (2026-12-28): todos os endpoints testados com o Insomnia na API em
  execução, com o código final. Tudo funcionando.
- **Versões:** EF Core Sqlite, EF Core Design e `dotnet-ef` 10.0.16.

### Diferenças em relação ao plano

- D21/CA36 e D22/CA37 acrescentaram duas regras ao `ValidadorDeCategoria`: Unicode inválido e
  nome que fica vazio, ou só com espaços, depois de normalizado.
- O CA34 seria só manual, mas também foi automatizado em `PersistenciaTestes.cs`, com um arquivo
  SQLite temporário. O teste recria o host no mesmo processo.
- O manifesto do `dotnet-ef` ficou em `dotnet-tools.json`, na raiz, onde o SDK o gerou.
- O `dotnet-ef` funcionou pelo `dotnet.cmd` sem ajustar o PATH. O risco da seção 7 não se confirmou.

### Impactos

- A API cria e atualiza o banco ao iniciar. Com `dotnet run`, o arquivo fica em
  `src/Despesas.Api/despesas.db`, ignorado pelo git.
- Mudança em entidade ou mapeamento exige nova migration. O comando está no `CLAUDE.md`.
- Testes de integração devem usar `FabricaApi`, para não criar um banco real.
- O `valor` pode voltar com outra escala na listagem (`45.90` no POST e `45.9` no GET). O valor é
  o mesmo; clientes devem comparar como número.

### Roteiro de validação manual

1. Rodar `./dotnet.cmd run --project src/Despesas.Api`.
2. Executar `src/Despesas.Api/Despesas.Api.http`: cadastrar categoria e despesa, renomear a
   categoria e listar o mês, que deve mostrar o novo nome.
3. Excluir a categoria em uso (409) e uma sem despesas (204).
4. Encerrar a API, iniciar de novo e repetir as listagens. Os dados devem continuar lá.
5. Encerrar a API.

### Pendências e limitações

- **D23:** valor com 29 ou mais casas decimais pode ser arredondado e aceito.
- Nome que começa com acento solto seguido de espaço (`"\u0301 Lazer"`) não é reconhecido como
  repetição de "Lazer". Um segundo `Trim` em `Categoria.NormalizarNome` resolveria.
- Sem regra definida, e hoje aceitos: `valor` enviado como texto (`"10.99"`), U+FFFE na descrição
  da despesa e caractere nulo no nome da categoria.
- Erros de leitura do JSON têm título em inglês ("Bad Request").
- Não verificados: requisições simultâneas reais, execução do arquivo `.http` e conteúdo do
  documento OpenAPI.

## 9. Adendos

- **2026-12-28, ordem no mesmo dia:** a D10 e o CA30 valem também entre categorias diferentes. O teste
  original usava uma só categoria e não percebeu a troca do desempate no commit 278d7b7. Correção e
  teste novo em `2026-12-28-ordem-da-listagem-por-mes.md`.
- **2026-12-28, endereços e tela:** a API passou para baixo de `/api`: `/categorias` e `/despesas` agora
  são `/api/categorias` e `/api/despesas`, e os endereços antigos deixaram de existir. `/categorias`
  passou a ser a tela de categorias, que esta demanda deixava fora do escopo. Os endereços citados acima
  são os da época. Detalhes em `2026-12-28-tela-de-categorias.md`.
