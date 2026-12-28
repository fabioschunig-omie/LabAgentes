using Despesas.Api.Aplicacao;
using Despesas.Api.Endpoints;
using Despesas.Api.Infraestrutura;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

// Em Development, o padrão é lançar exceção quando o JSON é inválido, o que viraria 500.
builder.Services.Configure<RouteHandlerOptions>(opcoes => opcoes.ThrowOnBadRequest = false);

// A connection string é lida dentro do callback para que os testes possam substituí-la.
builder.Services.AddDbContext<DespesasDbContext>((provedor, opcoes) =>
    opcoes.UseSqlite(provedor.GetRequiredService<IConfiguration>().GetConnectionString("Despesas")));

builder.Services.AddScoped<ICategoriaRepositorio, CategoriaRepositorio>();
builder.Services.AddScoped<IDespesaRepositorio, DespesaRepositorio>();
builder.Services.AddScoped<CategoriaServico>();
builder.Services.AddScoped<DespesaServico>();

var app = builder.Build();

using (var escopo = app.Services.CreateScope())
{
    escopo.ServiceProvider.GetRequiredService<DespesasDbContext>().Database.Migrate();
}

app.UseExceptionHandler();
app.UseStatusCodePages();

// no-cache: sem isso, o navegador pode manter uma versão antiga da tela após uma atualização.
var arquivosDaTela = new StaticFileOptions
{
    OnPrepareResponse = contexto => contexto.Context.Response.Headers.CacheControl = "no-cache"
};
app.UseStaticFiles(arquivosDaTela);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/saude", () => Results.Ok(new { status = "ok" }))
    .WithName("ObterSaude");

var api = app.MapGroup("/api");
api.MapCategorias();
api.MapDespesas();

app.MapFallbackToFile("/categorias", "categorias.html", arquivosDaTela).ExcludeFromDescription();

app.Run();

// Expõe a classe de entrada para os testes de integração (WebApplicationFactory).
public partial class Program;
