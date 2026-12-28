using System.Net;
using System.Net.Http.Json;
using static Despesas.Testes.Integracao.ClienteDaApi;

namespace Despesas.Testes.Integracao;

public sealed class CategoriasEndpointsTestes : IDisposable
{
    private const int IdInexistente = 999999;

    private readonly FabricaApi _fabrica = new();
    private readonly HttpClient _cliente;

    public CategoriasEndpointsTestes() => _cliente = _fabrica.CreateClient();

    public void Dispose()
    {
        _cliente.Dispose();
        _fabrica.Dispose();
    }

    private Task<HttpResponseMessage> RenomearAsync(int id, string nome) =>
        _cliente.PutAsJsonAsync($"/api/categorias/{id}", new { nome });

    // CA1
    [Fact]
    public async Task Cadastrar_NomeValido_Retorna201ComIdENome()
    {
        using var resposta = await _cliente.PostAsync("/api/categorias", Json("""{"nome":"Alimentação"}"""));

        var categoria = await resposta.LerAsync<CategoriaRecebida>(HttpStatusCode.Created);
        Assert.True(categoria.Id > 0);
        Assert.Equal("Alimentação", categoria.Nome);
        Assert.Equal([categoria], await _cliente.ListarCategoriasAsync());
    }

    // CA2
    [Fact]
    public async Task Listar_BancoNovo_Retorna200ComArrayVazio()
    {
        using var resposta = await _cliente.GetAsync("/api/categorias");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal("[]", await resposta.Content.ReadAsStringAsync());
    }

    // CA3
    [Fact]
    public async Task Listar_NomesComAcentoEMinuscula_RetornaEmOrdemAlfabetica()
    {
        await _cliente.CadastrarCategoriaAsync("Transporte");
        await _cliente.CadastrarCategoriaAsync("Água");
        await _cliente.CadastrarCategoriaAsync("alimentação");

        Assert.Equal(["Água", "alimentação", "Transporte"], await _cliente.ListarNomesDasCategoriasAsync());
    }

    // CA4
    [Theory]
    [InlineData("{}")]
    [InlineData("""{"nome":null}""")]
    [InlineData("""{"nome":""}""")]
    [InlineData("""{"nome":"   "}""")]
    public async Task Cadastrar_NomeAusenteOuEmBranco_Retorna400ComErroEmNome(string corpo)
    {
        using var resposta = await _cliente.PostAsync("/api/categorias", Json(corpo));

        await resposta.VerificarErrosNosCamposAsync("nome");
        Assert.Empty(await _cliente.ListarCategoriasAsync());
    }

    // CA4
    [Fact]
    public async Task Cadastrar_NomeCom50Caracteres_Retorna201()
    {
        var nome = new string('a', 50);

        Assert.Equal(nome, (await _cliente.CadastrarCategoriaAsync(nome)).Nome);
    }

    // CA4
    [Fact]
    public async Task Cadastrar_NomeCom51Caracteres_Retorna400ComErroEmNome()
    {
        using var resposta = await _cliente.PostAsJsonAsync("/api/categorias", new { nome = new string('a', 51) });

        await resposta.VerificarErrosNosCamposAsync("nome");
        Assert.Empty(await _cliente.ListarCategoriasAsync());
    }

    // CA4: o limite vale para o nome já sem os espaços das pontas (D19).
    [Fact]
    public async Task Cadastrar_NomeCom50CaracteresMaisEspacosNasPontas_Retorna201()
    {
        var nome = new string('a', 50);

        Assert.Equal(nome, (await _cliente.CadastrarCategoriaAsync($"  {nome}  ")).Nome);
    }

    // CA4
    [Fact]
    public async Task Cadastrar_NomeComEspacosNasPontas_DevolveEGravaSemEspacos()
    {
        var categoria = await _cliente.CadastrarCategoriaAsync("  Lazer  ");

        Assert.Equal("Lazer", categoria.Nome);
        Assert.Equal(["Lazer"], await _cliente.ListarNomesDasCategoriasAsync());
    }

    // CA5
    [Theory]
    [InlineData("Saúde")]
    [InlineData("SAÚDE")]
    [InlineData("saude")]
    [InlineData(" Saúde ")]
    public async Task Cadastrar_NomeEquivalenteAExistente_Retorna409SemDuplicar(string repetido)
    {
        var existente = await _cliente.CadastrarCategoriaAsync("Saúde");

        using var resposta = await _cliente.PostAsJsonAsync("/api/categorias", new { nome = repetido });

        await resposta.VerificarProblemaAsync(HttpStatusCode.Conflict);
        Assert.Equal([existente], await _cliente.ListarCategoriasAsync());
    }

    // CA6
    [Fact]
    public async Task Renomear_NomeValidoComEspacos_Retorna200EAtualizaAListagem()
    {
        var original = await _cliente.CadastrarCategoriaAsync("Alimentação");

        using var resposta = await RenomearAsync(original.Id, "  Mercado  ");

        var esperada = new CategoriaRecebida(original.Id, "Mercado");
        Assert.Equal(esperada, await resposta.LerAsync<CategoriaRecebida>(HttpStatusCode.OK));
        Assert.Equal([esperada], await _cliente.ListarCategoriasAsync());
    }

    // CA6: as demais categorias não podem ser atingidas, e o nome antigo fica livre.
    [Fact]
    public async Task Renomear_ComOutraCategoriaCadastrada_AlteraSoAInformadaELiberaONomeAntigo()
    {
        var original = await _cliente.CadastrarCategoriaAsync("Alimentação");
        await _cliente.CadastrarCategoriaAsync("Lazer");

        using var resposta = await RenomearAsync(original.Id, "Mercado");
        await resposta.LerAsync<CategoriaRecebida>(HttpStatusCode.OK);

        Assert.Equal(["Lazer", "Mercado"], await _cliente.ListarNomesDasCategoriasAsync());
        await _cliente.CadastrarCategoriaAsync("alimentacao");
        using var repetida = await _cliente.PostAsJsonAsync("/api/categorias", new { nome = "MERCADO" });
        await repetida.VerificarProblemaAsync(HttpStatusCode.Conflict);
    }

    // CA7
    [Theory]
    [InlineData("{}")]
    [InlineData("""{"nome":""}""")]
    [InlineData("""{"nome":"   "}""")]
    [InlineData("""{"nome":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"}""")] // 51
    public async Task Renomear_NomeInvalido_Retorna400EMantemONome(string corpo)
    {
        var original = await _cliente.CadastrarCategoriaAsync("Alimentação");

        using var resposta = await _cliente.PutAsync($"/api/categorias/{original.Id}", Json(corpo));

        await resposta.VerificarErrosNosCamposAsync("nome");
        Assert.Equal([original], await _cliente.ListarCategoriasAsync());
    }

    // CA8
    [Fact]
    public async Task Renomear_IdInexistente_Retorna404()
    {
        using var resposta = await RenomearAsync(IdInexistente, "Mercado");

        await resposta.VerificarProblemaAsync(HttpStatusCode.NotFound);
        Assert.Empty(await _cliente.ListarCategoriasAsync());
    }

    // CA9
    [Fact]
    public async Task Renomear_NomeEquivalenteAoDeOutra_Retorna409EMantemOsNomes()
    {
        var lazer = await _cliente.CadastrarCategoriaAsync("Lazer");
        var saude = await _cliente.CadastrarCategoriaAsync("Saúde");

        using var resposta = await RenomearAsync(lazer.Id, "saude");

        await resposta.VerificarProblemaAsync(HttpStatusCode.Conflict);
        Assert.Equal([lazer, saude], await _cliente.ListarCategoriasAsync());
    }

    // CA10
    [Theory]
    [InlineData("Saúde")]
    [InlineData("SAUDE")]
    [InlineData("Saude")]
    public async Task Renomear_VariacaoDoProprioNome_Retorna200ComONomeEnviado(string novoNome)
    {
        var original = await _cliente.CadastrarCategoriaAsync("Saude");

        using var resposta = await RenomearAsync(original.Id, novoNome);

        var esperada = new CategoriaRecebida(original.Id, novoNome);
        Assert.Equal(esperada, await resposta.LerAsync<CategoriaRecebida>(HttpStatusCode.OK));
        Assert.Equal([esperada], await _cliente.ListarCategoriasAsync());
    }

    // CA11
    [Fact]
    public async Task Renomear_CategoriaComDespesa_DespesaPassaAMostrarONovoNome()
    {
        var categoria = await _cliente.CadastrarCategoriaAsync("Alimentação");
        var despesa = await _cliente.CadastrarDespesaAsync(categoria.Id, "2026-12-10");

        using var resposta = await RenomearAsync(categoria.Id, "Mercado");
        await resposta.LerAsync<CategoriaRecebida>(HttpStatusCode.OK);

        var esperada = despesa with { Categoria = new CategoriaRecebida(categoria.Id, "Mercado") };
        Assert.Equal([esperada], await _cliente.ListarDespesasAsync("2026-12"));
    }

    // CA12
    [Fact]
    public async Task Excluir_SemDespesas_Retorna204ERepetirRetorna404()
    {
        var excluida = await _cliente.CadastrarCategoriaAsync("Alimentação");
        var mantida = await _cliente.CadastrarCategoriaAsync("Lazer");

        using var primeira = await _cliente.DeleteAsync($"/api/categorias/{excluida.Id}");

        Assert.Equal(HttpStatusCode.NoContent, primeira.StatusCode);
        Assert.Empty(await primeira.Content.ReadAsByteArrayAsync());
        Assert.Equal([mantida], await _cliente.ListarCategoriasAsync());

        using var segunda = await _cliente.DeleteAsync($"/api/categorias/{excluida.Id}");
        await segunda.VerificarProblemaAsync(HttpStatusCode.NotFound);
    }

    // CA13
    [Fact]
    public async Task Excluir_IdInexistente_Retorna404()
    {
        using var resposta = await _cliente.DeleteAsync($"/api/categorias/{IdInexistente}");

        await resposta.VerificarProblemaAsync(HttpStatusCode.NotFound);
    }

    // CA14
    [Fact]
    public async Task Excluir_ComDespesaVinculada_Retorna409EMantemCategoriaEDespesa()
    {
        var categoria = await _cliente.CadastrarCategoriaAsync("Alimentação");
        var despesa = await _cliente.CadastrarDespesaAsync(categoria.Id, "2026-12-10");

        using var resposta = await _cliente.DeleteAsync($"/api/categorias/{categoria.Id}");

        await resposta.VerificarProblemaAsync(HttpStatusCode.Conflict);
        Assert.Equal([categoria], await _cliente.ListarCategoriasAsync());
        Assert.Equal([despesa], await _cliente.ListarDespesasAsync("2026-12"));
    }

    // CA15: o id excluído não pode ser reaproveitado pela nova categoria.
    [Fact]
    public async Task Excluir_CategoriaSemDespesas_LiberaONomeERecusaOIdNaDespesa()
    {
        var excluida = await _cliente.CadastrarCategoriaAsync("Alimentação");
        using var exclusao = await _cliente.DeleteAsync($"/api/categorias/{excluida.Id}");
        Assert.Equal(HttpStatusCode.NoContent, exclusao.StatusCode);

        var nova = await _cliente.CadastrarCategoriaAsync("alimentacao");
        using var despesa = await _cliente.EnviarDespesaAsync(CorpoBase(excluida.Id));

        Assert.Equal("alimentacao", nova.Nome);
        await despesa.VerificarErrosNosCamposAsync("categoriaId");
    }

    // CA36
    [Theory]
    [InlineData("""{"nome":"Ali\uFFFEmento"}""")]
    [InlineData("""{"nome":"\uFFFE"}""")]
    public async Task Cadastrar_NomeComUnicodeInvalido_Retorna400SemGravar(string corpo)
    {
        using var resposta = await _cliente.PostAsync("/api/categorias", Json(corpo));

        await resposta.VerificarErrosNosCamposAsync("nome");
        Assert.Empty(await _cliente.ListarCategoriasAsync());
    }

    // CA36
    [Theory]
    [InlineData("""{"nome":"Ali\uFFFEmento"}""")]
    [InlineData("""{"nome":"\uFFFE"}""")]
    public async Task Renomear_NomeComUnicodeInvalido_Retorna400EMantemONome(string corpo)
    {
        var original = await _cliente.CadastrarCategoriaAsync("Alimentação");

        using var resposta = await _cliente.PutAsync($"/api/categorias/{original.Id}", Json(corpo));

        await resposta.VerificarErrosNosCamposAsync("nome");
        Assert.Equal([original], await _cliente.ListarCategoriasAsync());
    }

    // CA37
    [Theory]
    [InlineData("""{"nome":"\u0301"}""")]
    [InlineData("""{"nome":" \u0301 "}""")]
    public async Task Cadastrar_NomeSoComAcento_Retorna400SemGravar(string corpo)
    {
        using var resposta = await _cliente.PostAsync("/api/categorias", Json(corpo));

        await resposta.VerificarErrosNosCamposAsync("nome");
        Assert.Empty(await _cliente.ListarCategoriasAsync());
    }

    // CA37
    [Theory]
    [InlineData("""{"nome":"\u0301"}""")]
    [InlineData("""{"nome":" \u0301 "}""")]
    public async Task Renomear_NomeSoComAcento_Retorna400EMantemONome(string corpo)
    {
        var original = await _cliente.CadastrarCategoriaAsync("Alimentação");

        using var resposta = await _cliente.PutAsync($"/api/categorias/{original.Id}", Json(corpo));

        await resposta.VerificarErrosNosCamposAsync("nome");
        Assert.Equal([original], await _cliente.ListarCategoriasAsync());
    }

    // CA37
    [Fact]
    public async Task Cadastrar_NomeComLetraEAcentoCombinante_Retorna201()
    {
        using var resposta = await _cliente.PostAsync("/api/categorias", Json("""{"nome":"Sau\u0301de"}"""));

        var categoria = await resposta.LerAsync<CategoriaRecebida>(HttpStatusCode.Created);
        Assert.Equal("Sau\u0301de", categoria.Nome);
        Assert.Equal([categoria], await _cliente.ListarCategoriasAsync());
    }

    // CA37
    [Fact]
    public async Task Renomear_NomeComLetraEAcentoCombinante_Retorna200()
    {
        var original = await _cliente.CadastrarCategoriaAsync("Alimentação");

        using var resposta = await _cliente.PutAsync(
            $"/api/categorias/{original.Id}", Json("""{"nome":"Sau\u0301de"}"""));

        var esperada = new CategoriaRecebida(original.Id, "Sau\u0301de");
        Assert.Equal(esperada, await resposta.LerAsync<CategoriaRecebida>(HttpStatusCode.OK));
        Assert.Equal([esperada], await _cliente.ListarCategoriasAsync());
    }
}
