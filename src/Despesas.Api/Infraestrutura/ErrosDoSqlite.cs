using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Despesas.Api.Infraestrutura;

/// <summary>Reconhece as violações de regra que o banco garante, pelos códigos estendidos do SQLite.</summary>
public static class ErrosDoSqlite
{
    public const int ViolacaoDeUnicidade = 2067;
    public const int ViolacaoDeChaveEstrangeira = 787;

    // O SQLite executa ON DELETE RESTRICT como um gatilho interno. Se o esquema ganhar
    // gatilhos próprios, este código deixa de significar só chave estrangeira.
    public const int ViolacaoPorGatilho = 1811;

    public static bool EhNomeDuplicado(Exception excecao) =>
        ObterCodigo(excecao) == ViolacaoDeUnicidade;

    public static bool EhViolacaoDeChaveEstrangeira(Exception excecao) =>
        ObterCodigo(excecao) is ViolacaoDeChaveEstrangeira or ViolacaoPorGatilho;

    // SaveChanges lança DbUpdateException; ExecuteUpdate e ExecuteDelete, SqliteException direta.
    private static int? ObterCodigo(Exception excecao) => excecao switch
    {
        SqliteException sqlite => sqlite.SqliteExtendedErrorCode,
        DbUpdateException { InnerException: SqliteException sqlite } => sqlite.SqliteExtendedErrorCode,
        _ => null
    };
}
