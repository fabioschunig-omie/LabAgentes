# Tela de categorias

- **Classificação:** feature
- **Branch:** `feature/tela-de-categorias`, criada a partir da `main`
- **Protótipo:** `docs/prototipos/tela-de-categorias.html`
- **Situação:** concluída em 2026-12-28; validada manualmente pelo usuário e integrada à `main`

## 1. Entendimento

Criar a primeira tela do projeto, em `/categorias`, para listar, cadastrar, renomear e excluir
categorias. Como hoje esse endereço devolve o JSON da API, a API passa para baixo de `/api`. Isso
quebra o contrato atual de quem já a consome.

**Fora do escopo:** telas de despesas, menu e página inicial; busca, filtro e paginação; exclusão em
lote e desfazer; mover despesas entre categorias; autenticação; mudanças nas regras de categoria ou
despesa.

## 2. Situação antes da demanda

- A API já faz as quatro ações. Faltam a tela e o que a entrega ao navegador:
  `src/Despesas.Api/Program.cs` não serve arquivos estáticos.
- As rotas nascem em `Endpoints/CategoriasEndpoints.cs:9` (`/categorias`) e
  `Endpoints/DespesasEndpoints.cs:9` (`/despesas`), ligadas em `Program.cs:41-42`.
- Os 201 não têm cabeçalho `Location`. Nada a ajustar neles.
- O OpenAPI é gerado a partir das rotas, só em Development, e acompanha a mudança sozinho.
- A listagem não informa quais categorias têm despesas. Isso só aparece no 409 da exclusão.
- O limite de 50 caracteres vale depois de remover os espaços das pontas.

**Chamadas usadas pela tela**

| Ação | Chamada | Sucesso | Erros |
|---|---|---|---|
| Listar | GET `/api/categorias` | 200, `[{id, nome}]` em ordem alfabética, sem diferenciar maiúsculas e acentos | nenhum previsto |
| Cadastrar | POST `/api/categorias`, `{"nome"}` | 201, `{id, nome}` | 400, 409 |
| Renomear | PUT `/api/categorias/{id}`, `{"nome"}` | 200, `{id, nome}` | 400, 404, 409 |
| Excluir | DELETE `/api/categorias/{id}` | 204, sem corpo | 404, 409 |

**Mensagens da API** (origem em `src/Despesas.Api/Aplicacao`)

| Código | Campo do JSON | Texto | Origem |
|---|---|---|---|
| 400 | `errors.nome[0]` | O nome é obrigatório. | `ValidadorDeCategoria.cs:16` |
| 400 | `errors.nome[0]` | O nome deve ter até 50 caracteres. | `ValidadorDeCategoria.cs:20` |
| 400 | `errors.nome[0]` | O nome contém caracteres inválidos. | `ValidadorDeCategoria.cs:24` |
| 400 | `errors.nome[0]` | O nome não pode ter apenas acentos. | `ValidadorDeCategoria.cs:29` |
| 409 | `detail` | Já existe uma categoria com esse nome. | `CategoriaServico.cs:8` |
| 404 | `detail` | A categoria não foi encontrada. | `CategoriaServico.cs:9` |
| 409 | `detail` | A categoria tem despesas vinculadas e não pode ser excluída. | `CategoriaServico.cs:10` |

O `title` do erro é genérico e às vezes fica em inglês. A tela não o mostra.

## 3. Decisões tomadas

Todas respondidas pelo usuário em 2026-12-28.

| Decisão | Escolha | Alternativas descartadas |
|---|---|---|
| D1. Tecnologia | HTML, CSS e JavaScript puros, servidos pela própria API, sem pacote novo | Razor Pages, Blazor, React ou similar |
| D2. Endereço | Tela em `/categorias` e API sob `/api`. A recomendação era `/categorias.html`, sem quebra de contrato; o usuário escolheu ciente da quebra | `/categorias.html`, `/telas/categorias`, `/` |
| D3. Visual | Neutro: fonte do sistema, tema claro, uma cor de destaque, sem biblioteca | Identidade própria, biblioteca CSS |
| D4. Testes da tela | Automáticos por HTTP; comportamento verificado no navegador | Playwright para .NET |
| D5. Categoria em uso | Avisar depois da confirmação, com a mensagem do 409 | Informar na listagem e bloquear antes |
| D6. Validação do nome | Só na API, com o erro mostrado no campo | Repetir a validação na tela |
| D7. Endereços antigos da API | Deixam de existir | Transição temporária, redirecionamento 308 |
| D8. `/despesas` | Passa para `/api/despesas` nesta demanda | Mover só categorias |
| D9. `/saude` | Continua onde está | `/api/saude` |
| D10. Edição aberta ao iniciar outra ação | Renomear outra, excluir ou cadastrar fecha a edição sem salvar, como "Cancelar" | Bloquear as outras ações |
| D11. `Tab` na confirmação (surgiu na revisão) | Manter o comportamento nativo do `<dialog>`: o foco nunca alcança a página atrás, mas pode passar pela barra do navegador. O CA31 é lido assim | Circular o foco entre os botões com JavaScript |
| D12. `Enter` repetido (surgiu na verificação) | Ignorar a tecla mantida pressionada e um segundo `Enter` logo após o primeiro, como já ocorre com o clique duplo | Corrigir só a tecla mantida; deixar como pendência |

## 4. O que a tela faz

**Ações**

- **Listar:** ao abrir, mostra os nomes na ordem da API. O `id` não aparece.
- **Cadastrar:** campo "Nome" e botão "Cadastrar". `Enter` envia.
- **Renomear:** ação em cada categoria. Abre o campo "Nome" com o nome atual, "Salvar" e "Cancelar".
  Uma categoria por vez. Enviar o nome sem alteração é permitido.
- **Excluir:** ação em cada categoria, sempre com confirmação.

**Regras de comportamento**

- Depois de cada sucesso, buscar a lista de novo. A ordenação não é refeita no JavaScript.
- Durante carregamento ou envio, as ações que alteram dados ficam bloqueadas, e `Esc` e "Cancelar"
  também. Isso evita envio duplo e respostas fora de ordem.
- O bloqueio não pode fazer o foco se perder. O protótipo usa `aria-disabled` com um interceptador
  único, em vez de `disabled`.
- Texto de erro: `errors.nome[0]`; se não houver, `detail`; se não houver ou for 5xx, o texto genérico.
- Uma nova operação limpa as mensagens anteriores.
- Não validar o nome na tela nem usar `maxlength`, que cortaria texto colado em silêncio.
- Nomes entram com `textContent` ou `value`, nunca como HTML.
- Na recarga depois de salvar, a lista continua visível e bloqueada, com "Carregando categorias..."
  acima. Se a recarga falhar, a lista some e aparece o erro de carregamento.
- Foco nos demais casos: depois de um 404, vai para o campo de cadastro. Depois de "Tentar de novo",
  vai para o campo de cadastro ou, se falhar outra vez, volta ao botão. Se a recarga falhar após
  renomear, vai para "Tentar de novo".

**Estados e textos**

| Estado | Texto e comportamento | Âncora no protótipo |
|---|---|---|
| Lista | Categorias com "Renomear" e "Excluir" | `#lista` |
| Vazio | "Nenhuma categoria cadastrada." O cadastro continua disponível | `#vazio` |
| Carregando | "Carregando categorias..." | `#carregando` |
| Erro ao carregar (rede ou 5xx) | "Não foi possível carregar as categorias. Verifique se a API está em execução e tente de novo." Botão "Tentar de novo". Não mostrar lista antiga nem o texto de vazio | `#erro` |
| Enviando | "Salvando..." ou "Excluindo...", com as ações bloqueadas | `#salvando` |
| Sucesso | "Categoria cadastrada.", "Categoria renomeada." ou "Categoria excluída." | `#sucesso` |
| Erro no cadastro | Mensagem da API junto ao campo; o texto digitado permanece | `#erro-cadastro` |
| Renomeação | Campo preenchido, "Salvar" e "Cancelar" | `#renomear` |
| Erro na renomeação | Mensagem da API junto ao campo; a edição continua aberta | `#erro-renomear` |
| Confirmação | "Excluir a categoria "{nome}"?" no título e "Esta ação não pode ser desfeita." no texto. Botões "Excluir" e "Cancelar" | `#excluir` |
| Categoria em uso | Mensagem do 409 na confirmação, restando só "Fechar" | `#em-uso` |
| Não encontrada (404) | Fecha a edição ou confirmação, mostra a mensagem da API na página e recarrega a lista | `#nao-encontrada` |
| Falha de rede ao salvar ou excluir | "Não foi possível falar com o servidor. A alteração pode não ter sido feita. Tente de novo." Mantém o formulário ou a confirmação aberta | `#falha-ao-salvar` |
| 5xx, ou erro sem mensagem utilizável | "O servidor não conseguiu concluir a operação. Tente de novo." Mesmo comportamento | `#erro-servidor` |

As âncoras são só do protótipo.

## 5. Critérios de aceite

### Endereços e contrato

- **CA1:** GET `/categorias` retorna 200, sem redirecionamento, com `Content-Type` `text/html` e a
  página da tela. O mesmo ocorre com `Accept: application/json`.
- **CA2:** os arquivos `.css` e `.js` referenciados na página retornam 200, com tipos `text/css` e
  `text/javascript`. Nenhum recurso vem de outro domínio.
- **CA3:** página, CSS e JavaScript retornam `Cache-Control: no-cache`.
- **CA4:** as operações de categorias e despesas funcionam em `/api/categorias` e `/api/despesas`, com
  os mesmos corpos, códigos e erros de antes. Todos os testes existentes passam, sem remoção, `Skip`
  ou verificação alterada.
- **CA5:** PUT (com nome válido) e DELETE em `/api/categorias/999999` retornam 404 em
  `application/problem+json`, com `detail` "A categoria não foi encontrada.".
- **CA6:** com uma categoria `{X}` cadastrada, POST `/categorias` retorna 405, e PUT e DELETE
  `/categorias/{X}` retornam 404. A lista em `/api/categorias` não muda.
- **CA7:** GET `/despesas?mes=2026-12` e POST `/despesas` com corpo válido retornam 404, e nenhuma
  despesa é gravada.
- **CA8:** GET `/saude` continua retornando 200 com `status` "ok".
- **CA9:** em Development, `/openapi/v1.json` contém `/api/categorias`, `/api/categorias/{id}` e
  `/api/despesas`, e não contém `/categorias` nem `/despesas`.

### Listar

- **CA10:** com "Transporte", "Água" e "alimentação" cadastradas, a tela mostra "Água", "alimentação",
  "Transporte".
- **CA11:** com banco novo, mostra "Nenhuma categoria cadastrada." e permite cadastrar.
- **CA12:** com o GET pendente na abertura, mostra "Carregando categorias..." e não mostra o texto de
  vazio.
- **CA13:** com a tela já aberta, se o GET falhar por rede ou retornar 500, mostra o erro de
  carregamento. Restabelecida a API, "Tentar de novo" mostra a lista.

### Cadastrar

- **CA14:** cadastrar "  Lazer  " mostra "Lazer" na posição alfabética e "Categoria cadastrada.", limpa
  o campo e mantém o foco nele.
- **CA15:** enviar vazio ou `"   "` mostra "O nome é obrigatório." no campo.
- **CA16:** 51 caracteres mostram "O nome deve ter até 50 caracteres.", sem cortar o texto. 50
  caracteres são aceitos.
- **CA17:** com "Saúde" cadastrada, enviar "saude" mostra "Já existe uma categoria com esse nome." e
  mantém "saude" no campo.
- **CA18:** clique duplo em "Cadastrar" gera um único POST.

### Renomear

- **CA19:** renomear "Alimentação" para "Mercado" atualiza nome e posição e mostra "Categoria
  renomeada.".
- **CA20:** nome vazio, com 51 caracteres ou igual ao de outra categoria mostra a mensagem
  correspondente da API, e a edição continua aberta com o texto digitado.
- **CA21:** "Cancelar" ou `Esc` fecha a edição sem chamar a API e mantém o nome original.
- **CA22:** renomear categoria já excluída em outra aba fecha a edição, mostra "A categoria não foi
  encontrada." e a remove da lista.

### Excluir

- **CA23:** "Excluir" abre a confirmação com o nome, sem chamar a API. "Cancelar" ou `Esc` fecha sem
  excluir.
- **CA24:** confirmar a exclusão de categoria sem despesas a remove e mostra "Categoria excluída.". Se
  era a última, aparece o estado vazio.
- **CA25:** confirmar a exclusão de categoria com despesa mostra "A categoria tem despesas vinculadas e
  não pode ser excluída.". Resta só "Fechar", e a categoria continua na lista.
- **CA26:** excluir categoria já excluída em outra aba fecha a confirmação, mostra "A categoria não foi
  encontrada." e a remove da lista.

### Falhas ao salvar

- **CA27:** sem rede ao cadastrar, renomear ou excluir, aparece o texto de falha de rede. O texto
  digitado ou a confirmação permanece, e é possível tentar de novo.
- **CA28:** resposta 500, ou 400 sem `errors.nome` e sem `detail`, mostra "O servidor não conseguiu
  concluir a operação. Tente de novo.", nunca o `title`.
- **CA29:** se a gravação funcionar e a recarga da lista falhar, aparecem a mensagem de sucesso e o erro
  de carregamento.

### Teclado, acessibilidade e segurança

- **CA30:** todas as ações podem ser feitas só com `Tab`, `Shift+Tab`, `Enter`, `Espaço` e `Esc`, com
  foco sempre visível.
- **CA31:** a confirmação abre com foco em "Cancelar" e mantém o foco dentro dela. Ao cancelar ou
  fechar, o foco volta ao botão que a abriu. Após excluir, vai para o campo de cadastro.
- **CA32:** a edição abre com foco no campo. Ao salvar ou cancelar, o foco vai para "Renomear" da mesma
  categoria, mesmo que ela mude de posição.
- **CA33:** cada campo tem `label`; o erro é associado ao campo; mensagens de sucesso e erro são
  anunciadas por leitor de tela; os botões de cada linha incluem o nome da categoria no nome acessível.
- **CA34:** uma categoria chamada `<img src=x onerror=alert(1)>` aparece como texto na lista, na edição
  e na confirmação, sem executar nada.
- **CA35:** em 1280 e 500 pixels de largura não há rolagem horizontal, inclusive com nome de 50
  caracteres sem espaços.
- **CA36:** com uma edição aberta, renomear outra categoria, abrir uma exclusão ou enviar um cadastro
  fecha a edição sem salvar e mantém o nome original (D10).
- **CA37:** dois `Enter` seguidos, com até 400 ms de intervalo, ou `Enter` mantido pressionado no cadastro geram
  um único POST e mantêm "Categoria cadastrada.". `Enter` mantido no "Excluir" da confirmação exclui só
  aquela categoria e não cadastra o texto que estiver no campo "Nome" (D12).

## 6. Desenho

**API sob `/api`.** Em `Program.cs`, as rotas passam por um grupo. Os arquivos de endpoints não mudam,
pois `MapCategorias` e `MapDespesas` já aceitam qualquer `IEndpointRouteBuilder`.

```csharp
var api = app.MapGroup("/api");
api.MapCategorias();
api.MapDespesas();
```

**Tela em `/categorias`.** `MapFallbackToFile`, que já vem no ASP.NET Core, liga o endereço ao arquivo
sem redirecionar. O mesmo `StaticFileOptions` atende página, CSS e JavaScript, para o cache ser
definido uma só vez.

```csharp
// no-cache: sem isso, o navegador pode manter uma versão antiga da tela após uma atualização.
var arquivosDaTela = new StaticFileOptions
{
    OnPrepareResponse = contexto => contexto.Context.Response.Headers.CacheControl = "no-cache"
};
app.UseStaticFiles(arquivosDaTela);
// ...
app.MapFallbackToFile("/categorias", "categorias.html", arquivosDaTela).ExcludeFromDescription();
```

- O padrão `/categorias` é fixo: outros endereços inexistentes continuam em 404.
- A rota da tela aceita só GET e HEAD, daí o 405 esperado no CA6. O teste confirma.
- O arquivo também responde em `/categorias.html`. É inofensivo e não será divulgado.
- No HTML, usar `/categorias.css` e `/categorias.js`, começando com barra, para funcionar também em
  `/categorias/`.

`Dominio`, `Aplicacao`, `Infraestrutura` e o banco não mudam. Não há migration nem pacote novo.

## 7. Arquivos e pontos a mudar

**Produção (desenvolvedor)**

| Local | Mudança |
|---|---|
| `src/Despesas.Api/Program.cs`, após a linha 31 | `UseStaticFiles`, em todos os ambientes |
| `src/Despesas.Api/Program.cs:41-42` | Grupo `/api` e rota da tela |
| `src/Despesas.Api/wwwroot/categorias.html`, `categorias.css`, `categorias.js` | Criar |
| `src/Despesas.Api/Despesas.Api.http:7, 15, 19, 30, 34, 42` | Incluir `/api`. A linha 3 (`/saude`) não muda |

**Testes existentes (desenvolvedor):** só incluir `/api` no endereço.

| Arquivo em `tests/Despesas.Testes/Integracao` | Linhas |
|---|---|
| `ClienteDaApi.cs` | 26, 32, 62, 77 |
| `CategoriasEndpointsTestes.cs` | 23, 29, 41, 66, 85, 120, 151, 165, 231, 237, 245, 257, 269, 285, 299, 311, 325, 335, 349 |
| `DespesasEndpointsTestes.cs` | 166, 175, 272, 322 |

`PersistenciaTestes.cs` acompanha por usar `ClienteDaApi`. `SaudeEndpointTestes.cs` não muda.

**Testes novos (testador):** `TelaDeCategoriasTestes.cs` e `EnderecosDaApiTestes.cs`, em
`tests/Despesas.Testes/Integracao`.

**Documentação (orquestrador)**

| Local | Mudança |
|---|---|
| `CLAUDE.md` | Citar a tela e o endereço; incluir `wwwroot` na estrutura e a regra: API sob `/api`, telas fora dele, `/saude` como exceção |
| `2026-12-28-cadastro-de-despesas.md`, seção 9 | Adendo: endereços agora sob `/api` e tela criada |
| `2026-12-28-ordem-da-listagem-por-mes.md`, seção 9 | Adendo: o CA1 e o roteiro usam `/api/despesas` |

## 8. Passos

1. **Desenvolvedor, contrato:** aplicar o grupo `/api`, adaptar os testes existentes e o `.http`. Rodar
   a suíte antes de seguir, para separar falha de contrato de falha da tela.
2. **Desenvolvedor, tela:** servir os arquivos e criar os três de `wwwroot`, conforme o protótipo.
   - HTML com `lang="pt-BR"`, `<meta charset="utf-8">`, viewport e título "Categorias". Preferir
     `<dialog>` nativo na confirmação.
   - No JavaScript, uma única função chama a API e converte a resposta em sucesso ou mensagem de erro,
     para as quatro ações.
   - O servidor simulado e as âncoras do protótipo não vão para produção.
3. **Testador:** conferir a adaptação dos testes existentes e criar os novos (seção 9).
4. **Revisor:** revisar a branch contra o plano e o protótipo.
5. **Orquestrador:** rodar a suíte, verificar CA10 a CA37 no navegador, atualizar a documentação da
   seção 7 e completar este arquivo.

## 9. Estratégia de testes

**Unitários:** nenhum novo, pois não há regra nova em C#.

**Adaptação dos testes existentes**

- Em `git diff main -- tests`, cada linha alterada nos arquivos existentes deve diferir só por `/api`.
  Nomes, dados e verificações ficam iguais.
- **Atenção ao falso positivo:** `Excluir_IdInexistente_Retorna404` (`CategoriasEndpointsTestes.cs:245`)
  passaria mesmo com o endereço antigo, porque uma rota inexistente também retorna 404. Por isso:
  - procurar `"/categorias` e `"/despesas` nesses três arquivos não pode encontrar nada;
  - o CA5 confere o `detail`, que só a rota correta devolve.

**Integração, com `FabricaApi`**

- `TelaDeCategoriasTestes.cs`: CA1 a CA3. No CA2, extrair os endereços do HTML e buscar cada um.
- `EnderecosDaApiTestes.cs`: CA5, CA6, CA7 e CA9. Conferir também que nada foi gravado ou excluído.
- CA4 e CA8: suíte existente.

**Navegador:** CA10 a CA37, sem cobertura automática (D4).

## 10. Riscos

| Risco | Como perceber e tratar |
|---|---|
| Cliente antigo recebe HTML com status 200 em GET `/categorias` | Falha ao ler o JSON, sem erro HTTP. Atualizar o Insomnia e qualquer outro cliente antes de usar a nova versão |
| Teste adaptado que passa sem exercitar a rota | Conferências da seção 9 e CA5 |
| Regressão da tela sem teste automático | Repetir o roteiro quando a tela mudar; reavaliar a D4 na segunda tela |
| Falha de rede depois de a API gravar | Ao tentar de novo, o cadastro retorna 409 e a exclusão, 404. Não duplica dados, e o texto avisa que o resultado é incerto |
| Duas abas renomeando a mesma categoria | Vale a última gravação, sem aviso. A API já é assim |
| API executada de outra pasta não encontra `wwwroot` | A tela retorna 404. Usar o comando do `CLAUDE.md` |
| Sem autenticação, quem acessar o endereço pode alterar dados | O perfil atual atende só em `localhost`. Rever antes de expor na rede |
| Arquivos de `wwwroot` ficam públicos | Nada sensível deve ser colocado ali |
| API em execução bloqueia as DLLs | O build falha com arquivo em uso. Encerrar a API |

## 11. Resultado

A tela está em `/categorias`, e a API, em `/api`. Os 37 critérios foram verificados, com as ressalvas das
pendências.

- **Testes automáticos:** 188 aprovados, 0 falhas, 0 ignorados. Eram 169; os 19 novos cobrem CA1 a CA3,
  CA5 a CA7 e CA9. CA4 e CA8 são cobertos pela suíte que já existia.
- **Tela (CA10 a CA37):** 98 verificações aprovadas na versão final, no Edge sem janela, contra a API real
  com banco temporário. Um script temporário, que não foi guardado no repositório, enviou teclas e cliques
  pelo protocolo de depuração. Falhas de rede e respostas 400 e 500 foram simuladas no navegador.
- **Revisão:** aprovada depois de duas rodadas de correção.

### Correções durante a execução

| Problema | Origem | Correção |
|---|---|---|
| Clique duplo em "Cadastrar" trocava o sucesso por "O nome é obrigatório.", porque a API responde antes do segundo clique | Revisor | Ignorar, nos botões, um clique a menos de 500 ms e a até 10 px do anterior |
| Em 500 px, clique duplo no "Excluir" da lista apagava a categoria sem que a pergunta fosse lida | Revisor | A mesma regra, aplicada também ao `mousedown`, que move o foco |
| `Enter` repetido enviava o cadastro de novo ou, após uma exclusão, cadastrava o texto do campo "Nome" | Desenvolvedor, testador e revisor | Ignorar `Enter` mantido e um segundo `Enter` a menos de 500 ms, sem outra tecla entre os dois (D12) |

`evento.detail` não serve para reconhecer o clique duplo: volta a 1 quando o mouse se move poucos pixels
entre os cliques.

### Diferenças em relação ao protótipo

O protótipo não foi alterado e continua com estes defeitos, além dos três acima:

- `Esc` fechava a confirmação durante "Excluindo..." se o foco tivesse saído dela.
- O texto do botão bloqueado ficava ilegível com o mouse em cima.

O atraso de 600 ms do servidor simulado escondia os problemas de repetição. **Clique duplo e `Enter`
repetido devem ser testados sem atraso de rede.**

### Impactos

- Quebra de contrato: todos os endereços de categorias e despesas mudaram. Corpos, códigos e mensagens
  continuam iguais.
- GET `/categorias` devolve HTML com status 200. Um cliente antigo falha ao ler o JSON, sem erro HTTP.
- Depois de um erro, repetir o `Enter` em menos de 500 ms não faz nada.

### Roteiro de validação manual

No PowerShell:

1. `$env:ConnectionStrings__Despesas = "Data Source=$env:TEMP\despesas-validacao.db;Foreign Keys=True"`
2. `./dotnet.cmd run --project src/Despesas.Api` e abrir `http://localhost:5233/categorias`.
3. Conferir o estado vazio. Cadastrar "Transporte", "Água" e "alimentação" e conferir a ordem.
4. Tentar um nome vazio, um com 51 caracteres e "agua".
5. Renomear uma categoria. Abrir outra edição e sair com `Esc`.
6. Dar clique duplo em "Cadastrar" e em "Excluir", com a janela larga e com a janela estreita.
7. Para a categoria em uso, criar uma despesa com POST `/api/despesas`, usando o `id` de GET
   `/api/categorias`: `{"descricao":"Almoço","valor":45.90,"data":"2026-12-10","categoriaId":<id>}`.
   Depois, tentar excluir a categoria.
8. Abrir duas abas, excluir uma categoria em uma e tentar renomeá-la na outra.
9. Encerrar a API com a tela aberta, tentar cadastrar e conferir a mensagem.
10. Repetir as ações só com o teclado.
11. Rodar `Remove-Item Env:ConnectionStrings__Despesas`.

### Pendências e limitações

- **Insomnia:** as requisições salvas pelo usuário precisam passar para `/api`.
- **Leitor de tela:** o CA33 foi conferido só na marcação, sem um leitor real.
- **Outros navegadores e toque:** não testados. Em tela estreita, um toque duplo com mais de 10 px entre os
  toques ainda pode chegar ao "Excluir" da confirmação.
- **Clique duplo mais lento que 500 ms:** conta como dois cliques.
- **Textos da API:** só "A categoria não foi encontrada." é conferido por teste automático. Mudança nos
  outros textos aparece na tela sem que um teste falhe.
- **Regressões da tela:** não são detectadas por `dotnet test` (D4).
