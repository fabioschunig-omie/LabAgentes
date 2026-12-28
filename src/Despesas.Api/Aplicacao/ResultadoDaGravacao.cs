namespace Despesas.Api.Aplicacao;

/// <summary>Resultados previstos de uma gravação. Qualquer outra falha do banco segue como exceção.</summary>
public enum ResultadoDaGravacao
{
    Sucesso,
    NaoEncontrado,
    NomeDuplicado,
    CategoriaEmUso,
    CategoriaInexistente
}
