using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Microsoft.Data.Sqlite;

namespace Despesas.Testes.Integracao;

// Contrato visto por quem consome a API. A data fica em texto para conferir o formato, e um
// campo a mais na categoria faz a leitura falhar.
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record CategoriaRecebida(int Id, string Nome);

internal sealed record DespesaRecebida(
    int Id, string Descricao, decimal Valor, string Data, CategoriaRecebida Categoria);

/// <summary>Chamadas e verificações comuns aos testes de integração.</summary>
internal static class ClienteDaApi
{
    public static StringContent Json(string json) => new(json, Encoding.UTF8, "application/json");

    public static async Task<CategoriaRecebida> CadastrarCategoriaAsync(this HttpClient cliente, string nome)
    {
        using var resposta = await cliente.PostAsJsonAsync("/api/categorias", new { nome });
        return await resposta.LerAsync<CategoriaRecebida>(HttpStatusCode.Created);
    }

    public static async Task<List<CategoriaRecebida>> ListarCategoriasAsync(this HttpClient cliente)
    {
        using var resposta = await cliente.GetAsync("/api/categorias");
        return await resposta.LerAsync<List<CategoriaRecebida>>(HttpStatusCode.OK);
    }

    public static async Task<string[]> ListarNomesDasCategoriasAsync(this HttpClient cliente) =>
        [.. (await cliente.ListarCategoriasAsync()).Select(c => c.Nome)];

    /// <summary>Corpo base da seção 3 da demanda.</summary>
    public static JsonObject CorpoBase(int categoriaId) => new()
    {
        ["descricao"] = "Almoço",
        ["valor"] = 45.90m,
        ["data"] = "2026-12-10",
        ["categoriaId"] = categoriaId
    };

    /// <summary>Corpo base com um campo trocado pelo JSON informado; nulo remove o campo.</summary>
    public static JsonObject CorpoBaseCom(int categoriaId, string campo, string? json)
    {
        var corpo = CorpoBase(categoriaId);
        corpo.Remove(campo);
        if (json is not null)
        {
            corpo[campo] = JsonNode.Parse(json);
        }

        return corpo;
    }

    public static Task<HttpResponseMessage> EnviarDespesaAsync(this HttpClient cliente, JsonObject corpo) =>
        cliente.PostAsync("/api/despesas", Json(corpo.ToJsonString()));

    public static async Task<DespesaRecebida> CadastrarDespesaAsync(
        this HttpClient cliente, int categoriaId, string data, string descricao = "Almoço")
    {
        var corpo = CorpoBase(categoriaId);
        corpo["data"] = data;
        corpo["descricao"] = descricao;

        using var resposta = await cliente.EnviarDespesaAsync(corpo);
        return await resposta.LerAsync<DespesaRecebida>(HttpStatusCode.Created);
    }

    public static async Task<List<DespesaRecebida>> ListarDespesasAsync(this HttpClient cliente, string mes)
    {
        using var resposta = await cliente.GetAsync($"/api/despesas?mes={mes}");
        return await resposta.LerAsync<List<DespesaRecebida>>(HttpStatusCode.OK);
    }

    public static async Task<T> LerAsync<T>(this HttpResponseMessage resposta, HttpStatusCode esperado)
    {
        var texto = await resposta.Content.ReadAsStringAsync();
        Assert.True(
            esperado == resposta.StatusCode,
            $"Esperado {(int)esperado}, obtido {(int)resposta.StatusCode}. Corpo: {texto}");

        var valor = JsonSerializer.Deserialize<T>(texto, JsonSerializerOptions.Web);
        Assert.NotNull(valor);
        return valor;
    }

    /// <summary>CA33: formato comum a todos os erros. Devolve o corpo para verificações adicionais.</summary>
    public static async Task<JsonElement> VerificarProblemaAsync(
        this HttpResponseMessage resposta, HttpStatusCode esperado)
    {
        var texto = await resposta.Content.ReadAsStringAsync();
        Assert.True(
            esperado == resposta.StatusCode,
            $"Esperado {(int)esperado}, obtido {(int)resposta.StatusCode}. Corpo: {texto}");
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);

        var problema = JsonDocument.Parse(texto).RootElement;
        Assert.Equal((int)esperado, problema.GetProperty("status").GetInt32());
        return problema;
    }

    /// <summary>Verifica um 400 com erros exatamente nos campos informados, cada um com mensagem.</summary>
    public static async Task VerificarErrosNosCamposAsync(
        this HttpResponseMessage resposta, params string[] campos)
    {
        var problema = await resposta.VerificarProblemaAsync(HttpStatusCode.BadRequest);
        var erros = problema.GetProperty("errors").EnumerateObject().ToList();

        Assert.Equal(campos.Order(), erros.Select(e => e.Name).Order());
        Assert.All(erros, erro =>
        {
            Assert.NotEqual(0, erro.Value.GetArrayLength());
            Assert.All(erro.Value.EnumerateArray(), m => Assert.False(string.IsNullOrWhiteSpace(m.GetString())));
        });
    }

    /// <summary>
    /// Conta direto no banco. A listagem usa junção com a categoria e esconderia uma despesa órfã.
    /// </summary>
    public static long ContarNoBanco(this FabricaApi fabrica, string tabela)
    {
        using var conexao = new SqliteConnection(fabrica.StringDeConexao);
        conexao.Open();
        using var comando = conexao.CreateCommand();
        comando.CommandText = $"SELECT COUNT(*) FROM \"{tabela}\"";
        return (long)comando.ExecuteScalar()!;
    }
}
