namespace Despesas.Api.Dominio;

public class Despesa
{
    // Usado pelo EF Core.
    private Despesa()
    {
    }

    public Despesa(string descricao, decimal valor, DateOnly data, Categoria categoria)
    {
        Descricao = descricao.Trim();
        Valor = valor;
        Data = data;
        CategoriaId = categoria.Id;
        Categoria = categoria;
    }

    public int Id { get; init; }

    public string Descricao { get; private set; } = null!;

    public decimal Valor { get; private set; }

    public DateOnly Data { get; private set; }

    public int CategoriaId { get; private set; }

    public Categoria Categoria { get; private set; } = null!;
}
