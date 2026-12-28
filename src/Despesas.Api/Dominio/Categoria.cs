using System.Globalization;
using System.Text;

namespace Despesas.Api.Dominio;

public class Categoria
{
    // Usado pelo EF Core.
    private Categoria()
    {
    }

    public Categoria(string nome)
    {
        Nome = nome.Trim();
        NomeNormalizado = NormalizarNome(nome);
    }

    public int Id { get; init; }

    public string Nome { get; private set; } = null!;

    /// <summary>Chave de comparação e ordenação: ignora maiúsculas, acentos e espaços nas pontas.</summary>
    public string NomeNormalizado { get; private set; } = null!;

    public static string NormalizarNome(string nome)
    {
        var semAcentos = nome
            .Trim()
            .Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark);

        return string.Concat(semAcentos).ToUpperInvariant();
    }
}
