using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace Despesas.Testes.Integracao;

/// <summary>Sobe a API com um banco SQLite em memória, exclusivo desta instância.</summary>
public sealed class FabricaApi : WebApplicationFactory<Program>
{
    // O banco em memória existe só enquanto houver uma conexão aberta com ele.
    private readonly SqliteConnection _conexaoQueMantemOBanco;

    public FabricaApi()
    {
        _conexaoQueMantemOBanco = new SqliteConnection(StringDeConexao);
        _conexaoQueMantemOBanco.Open();
    }

    public string StringDeConexao { get; } =
        $"Data Source={Guid.NewGuid()};Mode=Memory;Cache=Shared;Foreign Keys=True";

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:Despesas", StringDeConexao);

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _conexaoQueMantemOBanco.Dispose();
        }
    }
}
