var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/saude", () => Results.Ok(new { status = "ok" }))
    .WithName("ObterSaude");

app.Run();

// Expõe a classe de entrada para os testes de integração (WebApplicationFactory).
public partial class Program;
