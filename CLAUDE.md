# LabAgentes

Laboratório para praticar o desenvolvimento com uma equipe de agentes. O produto é uma
API de controle de despesas: ASP.NET Core (.NET 10), SQLite e xUnit.

## Comandos

Use sempre o `dotnet.cmd` da raiz. O `dotnet` do PATH desta máquina não tem SDK.

- Compilar: `./dotnet.cmd build`
- Testar: `./dotnet.cmd test`
- Um teste: `./dotnet.cmd test --filter "FullyQualifiedName~NomeDoTeste"`
- Executar: `./dotnet.cmd run --project src/Despesas.Api` (http://localhost:5233)

Compilar e rodar testes por linha de comando é permitido e esperado neste projeto.
Encerre a API depois de usá-la: em execução, ela bloqueia as DLLs e o build falha.

## Estrutura

- `src/Despesas.Api`: a API
- `tests/Despesas.Testes`: testes unitários e de integração
- `docs/demandas`: um arquivo por demanda, com plano, decisões e resultado (memória técnica)

A arquitetura interna ainda não foi definida. Decisões desse tipo entram no plano da
demanda, com prós e contras, e são aprovadas pelo usuário.

## Convenções

- Nomes de domínio, testes, mensagens e commits em português.
- Nome de teste: `Metodo_Cenario_ResultadoEsperado`.
- Valores monetários em `decimal`, nunca `double` ou `float`.
- Erros da API no formato `ProblemDetails`.
- Pacote NuGet novo só se estiver previsto no plano aprovado.
