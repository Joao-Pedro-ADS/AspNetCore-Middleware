using Api.Auth;
using Api.Middleware;
using Core.Dtos;
using Core.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

// Autenticação em memória, compartilhada entre login e middleware.
builder.Services.AddSingleton<TokenStore>();

// CORS para o Blazor (Mockup) conseguir chamar a API de outra porta.
const string MockupCors = "mockup";
builder.Services.AddCors(options =>
{
    options.AddPolicy(MockupCors, policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors(MockupCors);

// >>> O middleware que faz a verificação fica ANTES dos endpoints. <<<
app.UseMiddleware<AuthCheckMiddleware>();

// "Catálogo" em memória — sempre com preço no servidor.
var catalog = new List<Product>
{
    new() { Id = 1, Name = "Teclado Mecânico", Price = 350.00m },
    new() { Id = 2, Name = "Mouse Gamer",      Price = 180.00m },
    new() { Id = 3, Name = "Monitor 27\"",     Price = 1450.00m },
};

// Rota de validação: confere credenciais e devolve um token.
app.MapPost("/login", (LoginRequest req, TokenStore tokens) =>
{
    var token = tokens.Login(req.Username, req.Password);
    return token is null
        ? Results.Unauthorized()
        : Results.Ok(new LoginResponse { Token = token });
});

// Rota de produtos: a forma da resposta depende do que o middleware decidiu.
app.MapGet("/products", (HttpContext ctx) =>
{
    var isAuthenticated = ctx.Items[AuthCheckMiddleware.IsAuthenticatedKey] is true;

    var result = catalog.Select(p => new ProductDto
    {
        Id = p.Id,
        Name = p.Name,
        // Logado -> preço real. Não logado -> null (some na resposta).
        Price = isAuthenticated ? p.Price : null,
    });

    return Results.Ok(result);
});

app.Run();
