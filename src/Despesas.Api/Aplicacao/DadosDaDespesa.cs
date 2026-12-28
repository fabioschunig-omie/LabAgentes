namespace Despesas.Api.Aplicacao;

/// <summary>Os campos são anuláveis para que a ausência gere erro de validação, e não de leitura.</summary>
public sealed record DadosDaDespesa(string? Descricao, decimal? Valor, DateOnly? Data, int? CategoriaId);
