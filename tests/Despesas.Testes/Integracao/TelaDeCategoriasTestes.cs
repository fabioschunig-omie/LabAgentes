using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Despesas.Testes.Integracao;

/// <summary>
/// O que o servidor entrega ao navegador (CA1 a CA3 da tela de categorias). O comportamento da
/// tela é verificado manualmente no navegador.
/// </summary>
public sealed partial class TelaDeCategoriasTestes : IDisposable
{
    private const string EnderecoDaTela = "/categorias";

    // Um redirecionamento seguido em silêncio esconderia a falha do CA1.
    private static readonly WebApplicationFactoryClientOptions SemRedirecionar = new() { AllowAutoRedirect = false };

    private readonly FabricaApi _fabrica = new();
    private readonly HttpClient _cliente;

    public TelaDeCategoriasTestes() => _cliente = _fabrica.CreateClient(SemRedirecionar);

    public void Dispose()
    {
        _cliente.Dispose();
        _fabrica.Dispose();
    }

    // CA1. A categoria cadastrada garante que a resposta não é a lista da API.
    [Theory]
    [InlineData(null)]
    [InlineData("text/html")]
    [InlineData("application/json")]
    public async Task ObterTela_QualquerAccept_Retorna200ComAPagina(string? accept)
    {
        await _cliente.CadastrarCategoriaAsync("Categoria de teste");
        using var requisicao = new HttpRequestMessage(HttpMethod.Get, EnderecoDaTela);
        if (accept is not null)
        {
            requisicao.Headers.Accept.ParseAdd(accept);
        }

        using var resposta = await _cliente.SendAsync(requisicao);

        await VerificarPaginaAsync(resposta);
    }

    // CA1, com a barra final prevista na seção 6 da demanda.
    [Fact]
    public async Task ObterTela_ComBarraNoFinal_Retorna200ComAPagina()
    {
        using var resposta = await _cliente.GetAsync($"{EnderecoDaTela}/");

        await VerificarPaginaAsync(resposta);
    }

    // CA1. Os arquivos são servidos em todos os ambientes, não só em Development.
    [Fact]
    public async Task ObterTela_EmProduction_Retorna200ComAPagina()
    {
        using var fabrica = _fabrica.WithWebHostBuilder(builder => builder.UseEnvironment("Production"));
        using var cliente = fabrica.CreateClient(SemRedirecionar);

        using var resposta = await cliente.GetAsync(EnderecoDaTela);

        await VerificarPaginaAsync(resposta);
    }

    // Seção 6: a rota da tela é fixa e não pode responder por endereços que não existem.
    [Theory]
    [InlineData("/categorias/1")]
    [InlineData("/inexistente")]
    [InlineData("/api/inexistente")]
    public async Task ObterEndereco_Inexistente_Retorna404(string endereco)
    {
        using var resposta = await _cliente.GetAsync(endereco);

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    // CA2
    [Fact]
    public async Task ObterRecursos_ReferenciadosNaPagina_Retorna200ComOTipoCorreto()
    {
        var enderecos = await ListarRecursosDaPaginaAsync();

        Assert.Contains(enderecos, e => e.EndsWith(".css"));
        Assert.Contains(enderecos, e => e.EndsWith(".js"));
        foreach (var endereco in enderecos)
        {
            using var resposta = await _cliente.GetAsync(endereco);

            Assert.True(HttpStatusCode.OK == resposta.StatusCode, $"{endereco}: {(int)resposta.StatusCode}");
            var tipoEsperado = Path.GetExtension(endereco) switch
            {
                ".css" => "text/css",
                ".js" => "text/javascript",
                _ => throw new InvalidOperationException($"Recurso não previsto no CA2: {endereco}")
            };
            Assert.Equal(tipoEsperado, resposta.Content.Headers.ContentType?.MediaType);
            Assert.NotEmpty(await resposta.Content.ReadAsByteArrayAsync());
        }
    }

    // CA2. Cobre também o que o CSS e o JavaScript buscam, além das referências da página.
    [Fact]
    public async Task ObterTela_PaginaCssEJavaScript_NaoReferenciamOutroDominio()
    {
        string[] enderecos = [EnderecoDaTela, .. await ListarRecursosDaPaginaAsync()];

        foreach (var endereco in enderecos)
        {
            var conteudo = await _cliente.GetStringAsync(endereco);

            Assert.True(
                !EnderecoExterno().IsMatch(conteudo),
                $"{endereco} referencia outro domínio: {EnderecoExterno().Match(conteudo).Value}");
        }
    }

    // CA3
    [Fact]
    public async Task ObterTela_PaginaCssEJavaScript_RetornamCacheControlNoCache()
    {
        var recursos = await ListarRecursosDaPaginaAsync();
        Assert.Contains(recursos, e => e.EndsWith(".css"));
        Assert.Contains(recursos, e => e.EndsWith(".js"));

        foreach (var endereco in (string[])[EnderecoDaTela, .. recursos])
        {
            using var resposta = await _cliente.GetAsync(endereco);

            Assert.True(HttpStatusCode.OK == resposta.StatusCode, $"{endereco}: {(int)resposta.StatusCode}");
            Assert.True(
                resposta.Headers.CacheControl?.ToString() == "no-cache",
                $"{endereco}: Cache-Control \"{resposta.Headers.CacheControl}\"");
        }
    }

    private static async Task VerificarPaginaAsync(HttpResponseMessage resposta)
    {
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal("text/html", resposta.Content.Headers.ContentType?.MediaType);

        var html = await resposta.Content.ReadAsStringAsync();
        Assert.StartsWith("<!DOCTYPE html>", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("<title>Categorias</title>", html);
    }

    private async Task<string[]> ListarRecursosDaPaginaAsync()
    {
        var html = await _cliente.GetStringAsync(EnderecoDaTela);
        return [.. Recurso().Matches(html).Select(m => m.Groups["endereco"].Value)];
    }

    // Endereços de <link href>, <script src>, <img src> e semelhantes. Um <a href> não é recurso.
    [GeneratedRegex("""<(?!a\b)[a-z]+\b[^>]*?\s(?:src|href)\s*=\s*["'](?<endereco>[^"']+)["']""", RegexOptions.IgnoreCase)]
    private static partial Regex Recurso();

    // "http://...", "https://..." ou "//..." entre aspas, crases ou no url() do CSS.
    [GeneratedRegex("""(?:["'`]|url\()\s*(?:https?:)?//[^\s"'`)]+""", RegexOptions.IgnoreCase)]
    private static partial Regex EnderecoExterno();
}
