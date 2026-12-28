# LabAgentes

Laboratório para praticar o desenvolvimento com uma equipe de agentes. O produto é uma
API de controle de despesas, com uma tela de categorias: ASP.NET Core (.NET 10), SQLite, xUnit e
HTML, CSS e JavaScript puros.

## Comandos

Use sempre o `dotnet.cmd` da raiz. O `dotnet` do PATH desta máquina não tem SDK.

- Compilar: `./dotnet.cmd build`
- Testar: `./dotnet.cmd test`
- Um teste: `./dotnet.cmd test --filter "FullyQualifiedName~NomeDoTeste"`
- Executar: `./dotnet.cmd run --project src/Despesas.Api` (API em http://localhost:5233/api,
  tela em http://localhost:5233/categorias)
- Restaurar o `dotnet-ef`: `./dotnet.cmd tool restore`
- Criar migration, sempre que uma entidade ou o mapeamento mudar:
  `./dotnet.cmd tool run dotnet-ef migrations add <Nome> --project src/Despesas.Api --output-dir Infraestrutura/Migracoes`

Compilar e rodar testes por linha de comando é permitido e esperado neste projeto.
Encerre a API depois de usá-la: em execução, ela bloqueia as DLLs e o build falha.

O banco `src/Despesas.Api/despesas.db` é do usuário. Agentes que executam a API usam um banco
temporário e outra porta (Bash):

    ConnectionStrings__Despesas="Data Source=$(cygpath -m "$TEMP")/labagentes-tela.db;Foreign Keys=True" ./dotnet.cmd run --project src/Despesas.Api -- --urls http://localhost:5240

Antes de começar, apague `labagentes-tela.db*` da pasta temporária. Para encerrar (PowerShell):

    Stop-Process -Id (Get-NetTCPConnection -LocalPort 5240 -State Listen | Select-Object -First 1).OwningProcess

## Estrutura

- `src/Despesas.Api`: a API
- `tests/Despesas.Testes`: testes unitários e de integração
- `docs/demandas`: um arquivo por demanda, com plano, decisões e resultado (memória técnica)
- `docs/prototipos`: protótipos de tela aprovados. São referência, não código de produção

A API é um único projeto em camadas, uma pasta para cada:

- `Dominio`: entidades e regras próprias delas
- `Aplicacao`: serviços, validadores, interfaces de repositório e `Resultado`. Não conhece
  HTTP, EF Core nem SQLite
- `Infraestrutura`: `DbContext`, repositórios, migrations e tradução dos erros do banco
- `Endpoints`: rotas (Minimal API), respostas e conversão de `Resultado` em HTTP
- `wwwroot`: telas. Os arquivos ficam públicos e chamam a API por HTTP

Rotas da API entram no grupo `/api`; telas ficam fora dele. `/saude` é a exceção.

`Endpoints` e `Infraestrutura` dependem de `Aplicacao`, que depende de `Dominio`. Só os
repositórios têm interface. Casos esperados (inválido, não encontrado, conflito) voltam em
`Resultado`, sem exceção.

Mudanças de arquitetura entram no plano da demanda, com prós e contras, e são aprovadas
pelo usuário.

## Convenções

- Nomes de domínio, testes, mensagens e commits em português.
- Nome de teste: `Metodo_Cenario_ResultadoEsperado`.
- Valores monetários em `decimal`, nunca `double` ou `float`.
- Erros da API no formato `ProblemDetails`.
- Pacote NuGet novo só se estiver previsto no plano aprovado.
