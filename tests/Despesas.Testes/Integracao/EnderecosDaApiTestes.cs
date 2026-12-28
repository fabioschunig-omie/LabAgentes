using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using static Despesas.Testes.Integracao.ClienteDaApi;

namespace Despesas.Testes.Integracao;

/// <summary>API sob /api e endereços antigos desativados (CA5, CA6, CA7 e CA9 da tela de categorias).</summary>
public sealed class EnderecosDaApiTestes : IDisposable
{
    private const string CategoriaNaoEncontrada = "A categoria não foi encontrada.";

    private readonly FabricaApi _fabrica = new();
    private readonly HttpClient _cliente;

    public EnderecosDaApiTestes() => _cliente = _fabrica.CreateClient();

    public void Dispose()
    {
        _cliente.Dispose();
        _fabrica.Dispose();
    }

    // CA5. O detail distingue a resposta da API do 404 de uma rota inexistente.
    [Fact]
    public async Task Renomear_IdInexistente_Retorna404ComDetailDaApi()
    {
        var existente = await _cliente.CadastrarCategoriaAsync("Alimentação");

        using var resposta = await _cliente.PutAsJsonAsync("/api/categorias/999999", new { nome = "Lazer" });

        var problema = await resposta.VerificarProblemaAsync(HttpStatusCode.NotFound);
        Assert.Equal(CategoriaNaoEncontrada, problema.GetProperty("detail").GetString());
        Assert.Equal([existente], await _cliente.ListarCategoriasAsync());
    }

    // CA5
    [Fact]
    public async Task Excluir_IdInexistente_Retorna404ComDetailDaApi()
    {
        var existente = await _cliente.CadastrarCategoriaAsync("Alimentação");

        using var resposta = await _cliente.DeleteAsync("/api/categorias/999999");

        var problema = await resposta.VerificarProblemaAsync(HttpStatusCode.NotFound);
        Assert.Equal(CategoriaNaoEncontrada, problema.GetProperty("detail").GetString());
        Assert.Equal([existente], await _cliente.ListarCategoriasAsync());
    }

    // CA6
    [Fact]
    public async Task Cadastrar_NoEnderecoAntigo_Retorna405SemGravar()
    {
        var existente = await _cliente.CadastrarCategoriaAsync("Alimentação");

        using var resposta = await _cliente.PostAsJsonAsync("/categorias", new { nome = "Lazer" });

        Assert.Equal(HttpStatusCode.MethodNotAllowed, resposta.StatusCode);
        Assert.Equal([existente], await _cliente.ListarCategoriasAsync());
    }

    // CA6
    [Fact]
    public async Task Renomear_NoEnderecoAntigo_Retorna404SemAlterar()
    {
        var existente = await _cliente.CadastrarCategoriaAsync("Alimentação");

        using var resposta = await _cliente.PutAsJsonAsync($"/categorias/{existente.Id}", new { nome = "Lazer" });

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Equal([existente], await _cliente.ListarCategoriasAsync());
    }

    // CA6
    [Fact]
    public async Task Excluir_NoEnderecoAntigo_Retorna404SemExcluir()
    {
        var existente = await _cliente.CadastrarCategoriaAsync("Alimentação");

        using var resposta = await _cliente.DeleteAsync($"/categorias/{existente.Id}");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Equal([existente], await _cliente.ListarCategoriasAsync());
    }

    // CA7. Há uma despesa no mês: se a rota antiga existisse, ela responderia 200.
    [Fact]
    public async Task ListarDespesas_NoEnderecoAntigo_Retorna404()
    {
        var categoria = await _cliente.CadastrarCategoriaAsync("Alimentação");
        await _cliente.CadastrarDespesaAsync(categoria.Id, "2026-12-10");

        using var resposta = await _cliente.GetAsync("/despesas?mes=2026-12");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    // CA7. O mesmo corpo é aceito no endereço novo, o que prova que o 404 não vem dos dados.
    [Fact]
    public async Task CadastrarDespesa_NoEnderecoAntigo_Retorna404SemGravar()
    {
        var categoria = await _cliente.CadastrarCategoriaAsync("Alimentação");
        var corpo = CorpoBase(categoria.Id);

        using var antiga = await _cliente.PostAsync("/despesas", Json(corpo.ToJsonString()));

        Assert.Equal(HttpStatusCode.NotFound, antiga.StatusCode);
        Assert.Equal(0, _fabrica.ContarNoBanco("Despesas"));

        using var nova = await _cliente.EnviarDespesaAsync(corpo);
        Assert.Equal(HttpStatusCode.Created, nova.StatusCode);
        Assert.Equal(1, _fabrica.ContarNoBanco("Despesas"));
    }

    // CA9. O ambiente é explícito para não depender da configuração da máquina.
    [Fact]
    public async Task ObterOpenApi_EmDevelopment_ListaSoOsEnderecosSobApi()
    {
        using var fabrica = _fabrica.WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        using var cliente = fabrica.CreateClient();

        using var resposta = await cliente.GetAsync("/openapi/v1.json");

        var documento = await resposta.LerAsync<JsonElement>(HttpStatusCode.OK);
        var enderecos = documento.GetProperty("paths").EnumerateObject().Select(p => p.Name).ToList();
        Assert.Contains("/api/categorias", enderecos);
        Assert.Contains("/api/categorias/{id}", enderecos);
        Assert.Contains("/api/despesas", enderecos);
        Assert.DoesNotContain(enderecos, e => e.StartsWith("/categorias") || e.StartsWith("/despesas"));
    }
}
