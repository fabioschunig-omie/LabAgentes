using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Despesas.Testes.Integracao;

public class SaudeEndpointTestes(WebApplicationFactory<Program> fabrica)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private sealed record RespostaSaude(string Status);

    [Fact]
    public async Task ObterSaude_ComApiNoAr_Retorna200ComStatusOk()
    {
        using var cliente = fabrica.CreateClient();

        using var resposta = await cliente.GetAsync("/saude");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await resposta.Content.ReadFromJsonAsync<RespostaSaude>();
        Assert.Equal("ok", corpo?.Status);
    }
}
