# Ordem das despesas do mesmo dia na listagem do mês

- **Classificação:** bug
- **Branch:** `fix/ordem-da-listagem-por-mes`, criada a partir de `debito/ajuste-listagem-por-mes`
- **Situação:** concluída em 2026-12-28; integrada à `main`. Validação manual dispensada pelo usuário. O sumiço relatado era fictício e foi encerrado (seção 9)

## 1. Entendimento

**Relato original:** "Algumas despesas não aparecem na listagem do mês, mas foram cadastradas".

O sumiço **não foi reproduzido** e fica como pendência (seção 7). Na investigação apareceu outro
defeito, tratado aqui: despesas do mesmo dia com categorias diferentes saem fora da ordem de
cadastro, contra a D10 e o CA30 de `2026-12-28-cadastro-de-despesas.md`.

**Fora do escopo:** correção, log ou diagnóstico para o sumiço; mudança de contrato, paginação,
filtro, migration ou pacote; refatoração da listagem.

## 2. Causa

- O commit 278d7b7 trocou `.ThenBy(d => d.Id)` por `.ThenBy(d => d.CategoriaId)` em
  `src/Despesas.Api/Infraestrutura/DespesaRepositorio.cs`. É a única alteração dele, e a `main` não
  o contém.
- O teste do CA30 usa uma só categoria, por isso a suíte (168 testes) passa com o defeito.
- Trocar o desempate muda a ordem, mas não remove linhas. Não explica o sumiço.

## 3. Decisões tomadas

Todas respondidas pelo usuário em 2026-12-28.

| Decisão | Escolha |
|---|---|
| D1 | O sumiço é relato de terceiros, sem caso concreto. A correção dele fica parada até haver dados |
| D2 | Voltar o desempate para `Id` e criar teste com categorias diferentes no mesmo dia |
| D3 | A branch parte da `debito/ajuste-listagem-por-mes`, com commit novo. A recomendação era partir da `main`; o usuário escolheu ciente de que dois commits que se anulam chegam à `main` |
| D4 | `testador` antes do `desenvolvedor`, para ver o teste falhar com o defeito |
| D5 | A branch `debito/ajuste-listagem-por-mes` é mantida por enquanto |

## 4. Critérios de aceite

Categorias cadastradas nesta ordem: "Alimentação" e "Transporte" (id maior).

- **CA1:** cadastradas, nesta ordem, "D" (2026-12-20, Alimentação), "B" (2026-12-05, Transporte), "C" (2026-12-05, Alimentação) e "A" (2026-12-05, Transporte), GET `/despesas?mes=2026-12` retorna 200 e exatamente B, C, A, D, cada uma com o `id` do cadastro e a sua categoria.
- **CA2:** o teste do CA1 falha com `.ThenBy(d => d.CategoriaId)`, devolvendo C, B, A, D, e passa com `.ThenBy(d => d.Id)`.
- **CA3:** ao final, `git diff main -- src` não mostra diferença.
- **CA4:** `./dotnet.cmd test` termina com 169 aprovados (168 atuais + 1), 0 falhas e 0 ignorados, sem alterar o teste atual do CA30.

## 5. Passos

1. **`testador`:** em `tests/Despesas.Testes/Integracao/DespesasEndpointsTestes.cs`, logo após o teste
   do CA30, criar `Listar_MesmoDiaComCategoriasDiferentes_RetornaPorOrdemDeCadastro`.
   - Usar os dados do CA1, `CadastrarCategoriaAsync`, `CadastrarDespesaAsync` e `ListarDespesasAsync`.
   - Verificar antes que o id de "Alimentação" é menor que o de "Transporte". É a premissa da ordem errada prevista no CA2.
   - Comparar os objetos devolvidos no cadastro com a listagem inteira.
   - Rodar a suíte. O esperado é só esse teste falhar. Guardar a saída como prova do CA2.
2. **`desenvolvedor`:** trocar `CategoriaId` por `Id` no `ThenBy` de `DespesaRepositorio.cs`. Nada mais.
3. **`testador`:** rodar a suíte completa e conferir CA1, CA2 e CA4.
4. **`revisor`:** revisar a branch contra este plano.
5. **Orquestrador:** rodar a suíte, conferir o CA3, completar este arquivo, incluir um adendo em
   `2026-12-28-cadastro-de-despesas.md` e fazer o commit local, sem push nem merge.

**Testes:** nenhum unitário novo, pois a ordem é definida na consulta e o repositório falso não a
executa. O teste de integração usa a API com SQLite em memória, via `FabricaApi`.

## 6. Riscos

| Risco | Como perceber e tratar |
|---|---|
| Entender que o sumiço foi corrigido | Informar na entrega que ele segue pendente |
| A branch `debito` ser integrada sem este fix | O defeito chega à `main`. Integrar esta branch, que já contém aquele commit |
| API em execução bloquear as DLLs | O build falha com arquivo em uso. O usuário encerra a API |

## 7. Sumiço de despesas (encerrado)

> Encerrado em 2026-12-28: o relato era fictício (seção 9). O texto abaixo fica como histórico da
> investigação. Não há dados a coletar.

**Verificado, sem reproduzir:**

- as 3 despesas do banco local, todas de 2026-12, aparecem na API em execução;
- em instância isolada, com banco temporário, 1095 despesas (todos os dias de 2026, 3 categorias)
  foram cadastradas em ordem aleatória, e nenhuma faltou;
- no banco local não há despesa órfã nem data fora do formato AAAA-MM-DD;
- na leitura do código, não há causa que faça sumir uma despesa gravada pela própria API.

**Hipóteses, nenhuma comprovada:**

| Hipótese | Como confirmar |
|---|---|
| O cliente envia a data em UTC: à noite, no último dia do mês, a despesa cai no mês seguinte | Comparar a data digitada com a gravada e procurar no mês seguinte |
| Dia e mês trocados, ou ano errado, no cliente | Procurar a descrição em todos os meses |
| Cadastro recusado com 400, sem o cliente mostrar | Status e corpo da resposta do POST |
| Outro arquivo de banco: o caminho `despesas.db` é relativo ao diretório de execução | Como a API foi iniciada e qual arquivo abriu |
| Banco copiado sem o arquivo `-wal` | Se houve cópia ou restauração com a API ligada |
| Gravação por fora da API: despesa órfã, ou data com hora no último dia do mês | Examinar o banco de quem relatou |
| A despesa estava na lista, em posição inesperada, por causa do 278d7b7 | Versão em uso e JSON completo da listagem |

**Dados a coletar com quem relatou:**

- descrição, valor, categoria, data da despesa e mês consultado;
- data e hora do cadastro, cliente usado e fuso;
- JSON enviado no POST, com status e corpo da resposta (o `id` é o dado mais útil);
- URL e JSON completo da listagem;
- ambiente, versão em execução, como a API foi iniciada e cópia do banco feita com a API encerrada.

## 8. Resultado

O desempate da listagem voltou para `Id`, e o CA1 tem teste automatizado. **O sumiço relatado não
foi corrigido**, pois não foi reproduzido (seção 7).

- **Testes:** 169 aprovados, 0 falhas, 0 ignorados.
- **CA2:** antes da correção, a suíte teve 168 aprovados e 1 falha, a do teste novo. O esperado era
  B, C, A, D (ids 2, 3, 4, 1), e a API devolveu C, B, A, D (ids 3, 2, 4, 1).
- **CA3:** `git diff main -- src` sem diferença.
- **Revisão:** aprovada, sem apontamentos bloqueantes.

### Impactos

- Só muda a ordem entre despesas do mesmo dia. Contrato, filtro e banco continuam iguais.
- Em relação à `main`, a branch acrescenta apenas o teste e a documentação.

### Roteiro de validação manual

A API não exclui despesas, por isso o roteiro usa um banco temporário. No PowerShell:

1. `$env:ConnectionStrings__Despesas = "Data Source=$env:TEMP\despesas-validacao.db;Foreign Keys=True"`
2. `./dotnet.cmd run --project src/Despesas.Api`
3. Cadastrar as categorias "Alimentação" e "Transporte", nessa ordem, e as quatro despesas do CA1.
4. Conferir que GET `/despesas?mes=2026-12` retorna B, C, A, D.
5. Encerrar a API e rodar `Remove-Item Env:ConnectionStrings__Despesas`.

### Pendências

Nenhuma.

## 9. Adendos

- **2026-12-28, origem do defeito:** o commit 278d7b7 foi um exercício de caça ao bug, pedido pelo
  usuário. O defeito foi inserido de propósito, e era o único.
- **2026-12-28, sumiço encerrado:** o usuário confirmou que o relato era fictício, criado para simular
  alguém descrevendo um bug de forma genérica. Não há defeito conhecido que faça despesas sumirem da
  listagem, e nada precisa ser investigado. Isso substitui a D1 e o que as seções 1, 6 e 8 dizem sobre
  a pendência.
- **2026-12-28, comentário do teste novo:** corrigido. O anterior dizia que, sem a verificação dos ids,
  a ordem por categoria poderia coincidir com a de cadastro, o que as categorias intercaladas impedem.
- **2026-12-28, integração:** merge na `main` no commit 1819f7a, com 169 testes aprovados. As branches
  `debito/ajuste-listagem-por-mes` e `fix/ordem-da-listagem-por-mes` foram excluídas.
- **2026-12-28, validação manual:** dispensada pelo usuário e não executada. O roteiro da seção 8 fica
  como referência.
- **2026-12-28, endereços:** a API passou para baixo de `/api`. O CA1 e o roteiro da seção 8 agora usam
  `/api/despesas` e `/api/categorias`. Detalhes em `2026-12-28-tela-de-categorias.md`.
