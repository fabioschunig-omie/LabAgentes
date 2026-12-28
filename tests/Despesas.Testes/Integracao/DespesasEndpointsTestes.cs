using System.Net;
using Despesas.Api.Aplicacao;
using Despesas.Api.Dominio;
using Despesas.Api.Infraestrutura;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using static Despesas.Testes.Integracao.ClienteDaApi;

namespace Despesas.Testes.Integracao;

public sealed class DespesasEndpointsTestes : IAsyncLifetime
{
    private readonly FabricaApi _fabrica = new();
    private HttpClient _cliente = null!;
    private CategoriaRecebida _categoria = null!;

    public async Task InitializeAsync()
    {
        _cliente = _fabrica.CreateClient();
        _categoria = await _cliente.CadastrarCategoriaAsync("Alimentação");
    }

    public Task DisposeAsync()
    {
        _cliente.Dispose();
        _fabrica.Dispose();
        return Task.CompletedTask;
    }

    private Task<HttpResponseMessage> EnviarComAsync(string campo, string? json) =>
        _cliente.EnviarDespesaAsync(CorpoBaseCom(_categoria.Id, campo, json));

    // CA16 e CA17
    [Fact]
    public async Task Cadastrar_CorpoBase_Retorna201EApareceNaListagemDoMes()
    {
        using var resposta = await _cliente.EnviarDespesaAsync(CorpoBase(_categoria.Id));

        var despesa = await resposta.LerAsync<DespesaRecebida>(HttpStatusCode.Created);
        Assert.True(despesa.Id > 0);
        Assert.Equal(
            new DespesaRecebida(
                despesa.Id, "Almoço", 45.90m, "2026-12-10", new CategoriaRecebida(_categoria.Id, "Alimentação")),
            despesa);
        Assert.Equal([despesa], await _cliente.ListarDespesasAsync("2026-12"));
    }

    // CA18
    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("-0.01")]
    [InlineData("10.999")]
    [InlineData("0.001")]
    public async Task Cadastrar_ValorForaDaRegra_Retorna400ComErroEmValor(string valor)
    {
        using var resposta = await EnviarComAsync("valor", valor);

        await resposta.VerificarErrosNosCamposAsync("valor");
        Assert.Equal(0, _fabrica.ContarNoBanco("Despesas"));
    }

    // CA18: o valor precisa voltar igual também na leitura do banco, inclusive o maior decimal.
    [Theory]
    [InlineData("0.01")]
    [InlineData("10.9")]
    [InlineData("10.99")]
    [InlineData("1000000")]
    [InlineData("79228162514264337593543950335")]
    public async Task Cadastrar_ValorValido_Retorna201EPreservaOValor(string valor)
    {
        var esperado = decimal.Parse(valor, System.Globalization.CultureInfo.InvariantCulture);

        using var resposta = await EnviarComAsync("valor", valor);

        Assert.Equal(esperado, (await resposta.LerAsync<DespesaRecebida>(HttpStatusCode.Created)).Valor);
        Assert.Equal(esperado, Assert.Single(await _cliente.ListarDespesasAsync("2026-12")).Valor);
    }

    // CA19
    [Theory]
    [InlineData(null)]
    [InlineData("\"\"")]
    [InlineData("\"   \"")]
    public async Task Cadastrar_DescricaoAusenteOuEmBranco_Retorna400ComErroEmDescricao(string? descricao)
    {
        using var resposta = await EnviarComAsync("descricao", descricao);

        await resposta.VerificarErrosNosCamposAsync("descricao");
    }

    // CA19
    [Fact]
    public async Task Cadastrar_DescricaoCom200Caracteres_Retorna201()
    {
        var descricao = new string('a', 200);

        var despesa = await _cliente.CadastrarDespesaAsync(_categoria.Id, "2026-12-10", descricao);

        Assert.Equal(descricao, despesa.Descricao);
    }

    // CA19
    [Fact]
    public async Task Cadastrar_DescricaoCom201Caracteres_Retorna400ComErroEmDescricao()
    {
        using var resposta = await EnviarComAsync("descricao", $"\"{new string('a', 201)}\"");

        await resposta.VerificarErrosNosCamposAsync("descricao");
    }

    // CA19
    [Fact]
    public async Task Cadastrar_DescricaoComEspacosNasPontas_DevolveEGravaSemEspacos()
    {
        var despesa = await _cliente.CadastrarDespesaAsync(_categoria.Id, "2026-12-10", "  Almoço  ");

        Assert.Equal("Almoço", despesa.Descricao);
        Assert.Equal("Almoço", Assert.Single(await _cliente.ListarDespesasAsync("2026-12")).Descricao);
    }

    // CA20
    [Theory]
    [InlineData(null)]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("999999")]
    public async Task Cadastrar_CategoriaAusenteOuInexistente_Retorna400ComErroEmCategoriaId(string? categoriaId)
    {
        using var resposta = await EnviarComAsync("categoriaId", categoriaId);

        await resposta.VerificarErrosNosCamposAsync("categoriaId");
        Assert.Equal(0, _fabrica.ContarNoBanco("Despesas"));
    }

    // CA21
    [Theory]
    [InlineData("valor")]
    [InlineData("data")]
    public async Task Cadastrar_CampoObrigatorioAusente_Retorna400ComErroNoCampo(string campo)
    {
        using var resposta = await EnviarComAsync(campo, null);

        await resposta.VerificarErrosNosCamposAsync(campo);
    }

    // CA22
    [Theory]
    [InlineData("data", "\"2026-02-30\"")]
    [InlineData("data", "\"31/12/2026\"")]
    [InlineData("valor", "\"abc\"")]
    [InlineData("categoriaId", "\"abc\"")]
    public async Task Cadastrar_CampoIlegivel_Retorna400(string campo, string json)
    {
        using var resposta = await EnviarComAsync(campo, json);

        await resposta.VerificarProblemaAsync(HttpStatusCode.BadRequest);
        Assert.Equal(0, _fabrica.ContarNoBanco("Despesas"));
    }

    // CA22
    [Fact]
    public async Task Cadastrar_CorpoVazio_Retorna400()
    {
        using var resposta = await _cliente.PostAsync("/api/despesas", Json(""));

        await resposta.VerificarProblemaAsync(HttpStatusCode.BadRequest);
    }

    // CA23
    [Fact]
    public async Task Cadastrar_ObjetoSemCampos_Retorna400ComErroNosQuatroCampos()
    {
        using var resposta = await _cliente.PostAsync("/api/despesas", Json("{}"));

        await resposta.VerificarErrosNosCamposAsync("descricao", "valor", "data", "categoriaId");
    }

    // CA23
    [Fact]
    public async Task Cadastrar_ValorInvalidoECategoriaInexistente_Retorna400ComOsDoisErros()
    {
        var corpo = CorpoBase(999999);
        corpo["valor"] = -1;

        using var resposta = await _cliente.EnviarDespesaAsync(corpo);

        await resposta.VerificarErrosNosCamposAsync("valor", "categoriaId");
    }

    // CA24
    [Fact]
    public async Task Cadastrar_DataFutura_Retorna201()
    {
        var despesa = await _cliente.CadastrarDespesaAsync(_categoria.Id, "2099-01-15");

        Assert.Equal("2099-01-15", despesa.Data);
        Assert.Equal([despesa], await _cliente.ListarDespesasAsync("2099-01"));
    }

    // CA25
    [Theory]
    [InlineData("valor", "0")]
    [InlineData("descricao", "\"\"")]
    [InlineData("categoriaId", "999999")]
    public async Task Cadastrar_Rejeitada_NaoGravaNada(string campo, string json)
    {
        using var resposta = await EnviarComAsync(campo, json);
        await resposta.VerificarErrosNosCamposAsync(campo);

        Assert.Empty(await _cliente.ListarDespesasAsync("2026-12"));
        Assert.Equal(0, _fabrica.ContarNoBanco("Despesas"));
    }

    // CA26
    [Fact]
    public async Task Cadastrar_CategoriaExcluidaAntesDaGravacao_Retorna400SemGravar()
    {
        using var fabricaComExclusao = _fabrica.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(servicos => servicos.AddScoped<ICategoriaRepositorio>(provedor =>
                new RepositorioQueExcluiAposObter(
                    new CategoriaRepositorio(provedor.GetRequiredService<DespesasDbContext>()),
                    _fabrica.StringDeConexao))));
        using var cliente = fabricaComExclusao.CreateClient();

        using var resposta = await cliente.EnviarDespesaAsync(CorpoBase(_categoria.Id));

        await resposta.VerificarErrosNosCamposAsync("categoriaId");
        Assert.Equal(0, _fabrica.ContarNoBanco("Categorias"));
        Assert.Equal(0, _fabrica.ContarNoBanco("Despesas"));
        Assert.Empty(await _cliente.ListarDespesasAsync("2026-12"));
    }

    // CA27
    [Fact]
    public async Task Listar_DespesasNosLimitesDoMes_RetornaSoAsDoMes()
    {
        await _cliente.CadastrarDespesaAsync(_categoria.Id, "2026-01-31");
        var primeira = await _cliente.CadastrarDespesaAsync(_categoria.Id, "2026-02-01");
        var ultima = await _cliente.CadastrarDespesaAsync(_categoria.Id, "2026-02-28");
        await _cliente.CadastrarDespesaAsync(_categoria.Id, "2026-03-01");

        Assert.Equal([primeira, ultima], await _cliente.ListarDespesasAsync("2026-02"));
    }

    // CA27
    [Fact]
    public async Task Listar_FevereiroDeAnoBissexto_IncluiODia29()
    {
        var despesa = await _cliente.CadastrarDespesaAsync(_categoria.Id, "2028-02-29");

        Assert.Equal([despesa], await _cliente.ListarDespesasAsync("2028-02"));
    }

    // CA28
    [Fact]
    public async Task Listar_MesmoMesEmAnosDiferentes_RetornaSoODoAnoPedido()
    {
        await _cliente.CadastrarDespesaAsync(_categoria.Id, "2025-12-10");
        var de2026 = await _cliente.CadastrarDespesaAsync(_categoria.Id, "2026-12-10");

        Assert.Equal([de2026], await _cliente.ListarDespesasAsync("2026-12"));
    }

    // CA29
    [Fact]
    public async Task Listar_MesSemDespesas_Retorna200ComArrayVazio()
    {
        await _cliente.CadastrarDespesaAsync(_categoria.Id, "2026-12-10");

        using var resposta = await _cliente.GetAsync("/api/despesas?mes=2026-11");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal("[]", await resposta.Content.ReadAsStringAsync());
    }

    // CA30
    [Fact]
    public async Task Listar_DatasForaDeOrdem_RetornaPorDataEDepoisPorCadastro()
    {
        // Descrições em ordem alfabética inversa, para não coincidir com a ordem esperada.
        await _cliente.CadastrarDespesaAsync(_categoria.Id, "2026-12-20", "C");
        await _cliente.CadastrarDespesaAsync(_categoria.Id, "2026-12-05", "B");
        await _cliente.CadastrarDespesaAsync(_categoria.Id, "2026-12-05", "A");

        var despesas = await _cliente.ListarDespesasAsync("2026-12");

        Assert.Equal(
            [("2026-12-05", "B"), ("2026-12-05", "A"), ("2026-12-20", "C")],
            despesas.Select(d => (d.Data, d.Descricao)));
    }

    // CA30, com categorias diferentes no mesmo dia: a categoria não pode interferir na ordem.
    [Fact]
    public async Task Listar_MesmoDiaComCategoriasDiferentes_RetornaPorOrdemDeCadastro()
    {
        var transporte = await _cliente.CadastrarCategoriaAsync("Transporte");
        // Premissa: por categoria, a ordem do dia 05 seria C, B, A, e não a de cadastro (B, C, A).
        Assert.True(_categoria.Id < transporte.Id);

        var d = await _cliente.CadastrarDespesaAsync(_categoria.Id, "2026-12-20", "D");
        var b = await _cliente.CadastrarDespesaAsync(transporte.Id, "2026-12-05", "B");
        var c = await _cliente.CadastrarDespesaAsync(_categoria.Id, "2026-12-05", "C");
        var a = await _cliente.CadastrarDespesaAsync(transporte.Id, "2026-12-05", "A");

        Assert.Equal([b, c, a, d], await _cliente.ListarDespesasAsync("2026-12"));
    }

    // CA31
    [Theory]
    [InlineData("")]
    [InlineData("?mes=")]
    [InlineData("?mes=2026-13")]
    [InlineData("?mes=2026-00")]
    [InlineData("?mes=2026-1")]
    [InlineData("?mes=12/2026")]
    [InlineData("?mes=2026-12-01")]
    [InlineData("?mes=abc")]
    public async Task Listar_MesAusenteOuInvalido_Retorna400ComErroEmMes(string consulta)
    {
        using var resposta = await _cliente.GetAsync($"/api/despesas{consulta}");

        await resposta.VerificarErrosNosCamposAsync("mes");
    }

    // CA32
    [Fact]
    public async Task Listar_UltimoMesPossivel_Retorna200ComADespesaDoUltimoDia()
    {
        var despesa = await _cliente.CadastrarDespesaAsync(_categoria.Id, "9999-12-31");

        Assert.Equal([despesa], await _cliente.ListarDespesasAsync("9999-12"));
    }

    /// <summary>
    /// Simula outra requisição que exclui a categoria logo depois de ela ser verificada.
    /// </summary>
    private sealed class RepositorioQueExcluiAposObter(ICategoriaRepositorio real, string stringDeConexao)
        : ICategoriaRepositorio
    {
        public async Task<Categoria?> ObterAsync(int id, CancellationToken ct)
        {
            var categoria = await real.ObterAsync(id, ct);
            Assert.NotNull(categoria);

            await using var conexao = new SqliteConnection(stringDeConexao);
            await conexao.OpenAsync(ct);
            await using var comando = conexao.CreateCommand();
            comando.CommandText = "DELETE FROM \"Categorias\" WHERE \"Id\" = $id";
            comando.Parameters.AddWithValue("$id", id);
            Assert.Equal(1, await comando.ExecuteNonQueryAsync(ct));

            return categoria;
        }

        public Task<IReadOnlyList<Categoria>> ListarAsync(CancellationToken ct) => real.ListarAsync(ct);

        public Task<ResultadoDaGravacao> AdicionarAsync(Categoria categoria, CancellationToken ct) =>
            real.AdicionarAsync(categoria, ct);

        public Task<ResultadoDaGravacao> RenomearAsync(int id, string nome, CancellationToken ct) =>
            real.RenomearAsync(id, nome, ct);

        public Task<ResultadoDaGravacao> ExcluirAsync(int id, CancellationToken ct) => real.ExcluirAsync(id, ct);
    }
}
