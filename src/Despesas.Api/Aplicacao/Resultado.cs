namespace Despesas.Api.Aplicacao;

public enum Situacao
{
    Sucesso,
    Invalido,
    NaoEncontrado,
    Conflito
}

/// <summary>Resposta de um serviço. Casos esperados chegam aqui, sem exceção.</summary>
public class Resultado
{
    private static readonly IReadOnlyDictionary<string, string[]> SemErros = new Dictionary<string, string[]>();

    protected Resultado(
        Situacao situacao,
        string? mensagem = null,
        IReadOnlyDictionary<string, string[]>? erros = null)
    {
        Situacao = situacao;
        Mensagem = mensagem;
        Erros = erros ?? SemErros;
    }

    public Situacao Situacao { get; }

    /// <summary>Preenchida em <see cref="Situacao.NaoEncontrado"/> e <see cref="Situacao.Conflito"/>.</summary>
    public string? Mensagem { get; }

    /// <summary>Mensagens por campo, preenchidas em <see cref="Situacao.Invalido"/>.</summary>
    public IReadOnlyDictionary<string, string[]> Erros { get; }

    public static Resultado Sucesso() => new(Situacao.Sucesso);

    public static Resultado NaoEncontrado(string mensagem) => new(Situacao.NaoEncontrado, mensagem);

    public static Resultado Conflito(string mensagem) => new(Situacao.Conflito, mensagem);
}

public sealed class Resultado<T> : Resultado
{
    private Resultado(
        Situacao situacao,
        T? valor = default,
        string? mensagem = null,
        IReadOnlyDictionary<string, string[]>? erros = null)
        : base(situacao, mensagem, erros)
    {
        Valor = valor;
    }

    /// <summary>Preenchido em <see cref="Situacao.Sucesso"/>.</summary>
    public T? Valor { get; }

    public static Resultado<T> Sucesso(T valor) => new(Situacao.Sucesso, valor);

    public static Resultado<T> Invalido(IReadOnlyDictionary<string, string[]> erros) =>
        new(Situacao.Invalido, erros: erros);

    public static new Resultado<T> NaoEncontrado(string mensagem) =>
        new(Situacao.NaoEncontrado, mensagem: mensagem);

    public static new Resultado<T> Conflito(string mensagem) =>
        new(Situacao.Conflito, mensagem: mensagem);
}
