using Microsoft.AspNetCore.Hosting;

namespace Despesas.Testes.Integracao;

public sealed class PersistenciaTestes : IDisposable
{
    private readonly string _arquivo = Path.Combine(Path.GetTempPath(), $"despesas-teste-{Guid.NewGuid()}.db");

    public void Dispose() => File.Delete(_arquivo);

    // CA34. Cada execução é um host novo, que passa pela inicialização e pelas migrations de
    // novo, sobre o mesmo arquivo.
    [Fact]
    public async Task Reiniciar_ComBancoEmArquivo_MantemCategoriasEDespesas()
    {
        CategoriaRecebida categoria = null!;
        DespesaRecebida despesa = null!;

        await ExecutarApiAsync(async cliente =>
        {
            categoria = await cliente.CadastrarCategoriaAsync("Alimentação");
            despesa = await cliente.CadastrarDespesaAsync(categoria.Id, "2026-12-10");
        });

        await ExecutarApiAsync(async cliente =>
        {
            Assert.Equal([categoria], await cliente.ListarCategoriasAsync());
            Assert.Equal([despesa], await cliente.ListarDespesasAsync("2026-12"));
        });
    }

    private async Task ExecutarApiAsync(Func<HttpClient, Task> acao)
    {
        using var fabrica = new FabricaApi();
        // Pooling=False libera o arquivo ao fechar a conexão, para que ele possa ser apagado.
        using var fabricaComArquivo = fabrica.WithWebHostBuilder(builder => builder.UseSetting(
            "ConnectionStrings:Despesas", $"Data Source={_arquivo};Foreign Keys=True;Pooling=False"));
        using var cliente = fabricaComArquivo.CreateClient();

        await acao(cliente);

        Assert.True(File.Exists(_arquivo), "A API não usou o arquivo temporário.");
    }
}
