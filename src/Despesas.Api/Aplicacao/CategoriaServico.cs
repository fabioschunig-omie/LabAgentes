using System.Diagnostics;
using Despesas.Api.Dominio;

namespace Despesas.Api.Aplicacao;

public sealed class CategoriaServico(ICategoriaRepositorio repositorio)
{
    private const string MensagemNomeDuplicado = "Já existe uma categoria com esse nome.";
    private const string MensagemNaoEncontrada = "A categoria não foi encontrada.";
    private const string MensagemEmUso = "A categoria tem despesas vinculadas e não pode ser excluída.";

    public Task<IReadOnlyList<Categoria>> ListarAsync(CancellationToken ct) => repositorio.ListarAsync(ct);

    public async Task<Resultado<Categoria>> CadastrarAsync(DadosDaCategoria dados, CancellationToken ct)
    {
        var erros = ValidadorDeCategoria.Validar(dados);
        if (erros.Count > 0)
        {
            return Resultado<Categoria>.Invalido(erros);
        }

        var categoria = new Categoria(dados.Nome!);

        return await repositorio.AdicionarAsync(categoria, ct) switch
        {
            ResultadoDaGravacao.Sucesso => Resultado<Categoria>.Sucesso(categoria),
            ResultadoDaGravacao.NomeDuplicado => Resultado<Categoria>.Conflito(MensagemNomeDuplicado),
            var inesperado => throw new UnreachableException($"Resultado não previsto no cadastro: {inesperado}.")
        };
    }

    public async Task<Resultado<Categoria>> RenomearAsync(int id, DadosDaCategoria dados, CancellationToken ct)
    {
        var erros = ValidadorDeCategoria.Validar(dados);
        if (erros.Count > 0)
        {
            return Resultado<Categoria>.Invalido(erros);
        }

        var categoria = new Categoria(dados.Nome!) { Id = id };

        return await repositorio.RenomearAsync(id, categoria.Nome, ct) switch
        {
            ResultadoDaGravacao.Sucesso => Resultado<Categoria>.Sucesso(categoria),
            ResultadoDaGravacao.NaoEncontrado => Resultado<Categoria>.NaoEncontrado(MensagemNaoEncontrada),
            ResultadoDaGravacao.NomeDuplicado => Resultado<Categoria>.Conflito(MensagemNomeDuplicado),
            var inesperado => throw new UnreachableException($"Resultado não previsto na renomeação: {inesperado}.")
        };
    }

    public async Task<Resultado> ExcluirAsync(int id, CancellationToken ct) =>
        await repositorio.ExcluirAsync(id, ct) switch
        {
            ResultadoDaGravacao.Sucesso => Resultado.Sucesso(),
            ResultadoDaGravacao.NaoEncontrado => Resultado.NaoEncontrado(MensagemNaoEncontrada),
            ResultadoDaGravacao.CategoriaEmUso => Resultado.Conflito(MensagemEmUso),
            var inesperado => throw new UnreachableException($"Resultado não previsto na exclusão: {inesperado}.")
        };
}
