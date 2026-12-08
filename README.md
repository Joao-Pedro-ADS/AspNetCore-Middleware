# ASP.NET Core Middleware

Projeto de estudo sobre o pipeline de requisições do ASP.NET Core e o controle de acesso a informações em uma API consumida por um cliente Blazor WebAssembly.

O exemplo utiliza um catálogo de produtos: visitantes podem consultar os produtos, mas seus preços são disponibilizados somente após a autenticação. A decisão sobre os dados retornados ocorre no servidor.

## Como funciona

```mermaid
flowchart LR
    Client["Blazor WebAssembly"] --> Middleware["AuthCheckMiddleware"]
    Middleware --> Store["TokenStore"]
    Middleware --> Endpoint["Endpoint /products"]
    Endpoint --> Response["DTO com ou sem preço"]
```

O middleware verifica o token Bearer recebido, consulta o armazenamento em memória e registra o estado de autenticação em `HttpContext.Items`. O endpoint utiliza esse estado para construir a resposta.

| Requisição | Comportamento esperado |
| --- | --- |
| GET /products sem token | Produtos com preço nulo |
| POST /login com credenciais de demonstração | Retorna um token |
| GET /products com token válido | Produtos com preços |
| POST /login com credenciais inválidas | HTTP 401 |

## Estrutura

- `src/Core`: modelos e DTOs compartilhados.
- `src/Api`: API ASP.NET Core, middleware e armazenamento de tokens.
- `src/Mockup`: cliente Blazor WebAssembly.

## Execução local

Requisito: SDK .NET 10.

Na raiz do repositório, execute a API:

```bash
dotnet run --project src/Api
```

Em outro terminal, execute o cliente:

```bash
dotnet run --project src/Mockup
```

As portas documentadas são 5042 (API) e 5140 (cliente). Abra a URL do cliente indicada no terminal. As credenciais fictícias para demonstração são `admin` / `123`.

## Limitações

Este projeto é uma prova de conceito, não uma implementação de autenticação para produção. Utiliza credenciais fixas, tokens GUID armazenados em memória, CORS permissivo e estado de autenticação mantido na memória do cliente. A atualização da página encerra a sessão do cliente.

Para aplicações reais, avalie os mecanismos nativos de autenticação e autorização do ASP.NET Core, políticas de acesso e gerenciamento adequado de credenciais e sessões.

Veja também [Proteção por middleware](PROTECAO-POR-MIDDLEWARE.md).
