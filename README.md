# Middleware

Projeto de demonstração contendo uma API ASP.NET Core protegida por middleware de autenticação e um cliente Blazor WebAssembly consumindo a API.

## Estrutura do Projeto

```text
Middleware.slnx
src/
├── Core/                             # Models e DTOs (sem dependências)
│   ├── Models/
│   │   └── Product.cs                # Product { Id, Name, Price }
│   └── Dtos/
│       ├── ProductDto.cs             # Price é decimal? (null = oculto)
│       ├── LoginRequest.cs
│       └── LoginResponse.cs
│
├── Api/                              # Web API (http://localhost:5042)
│   ├── Auth/
│   │   └── TokenStore.cs             # Valida admin/123 e armazena tokens em memória
│   ├── Middleware/
│   │   └── AuthCheckMiddleware.cs    # Middleware central de autenticação
│   └── Program.cs                    # Endpoints /login, /products e configuração CORS
│
└── Mockup/                           # Blazor WebAssembly (http://localhost:5140)
    ├── Services/
    │   └── AuthState.cs              # Armazena o token em memória
    └── Pages/
        ├── Login.razor               # Página de login
        └── Home.razor                # Lista de produtos
```

---

# Como a proteção funciona

Toda a lógica de autenticação está centralizada no `AuthCheckMiddleware`, executado antes dos endpoints.

Fluxo:

1. Lê o cabeçalho:

   ```http
   Authorization: Bearer <token>
   ```

2. Consulta o `TokenStore` para verificar se o token é válido.

3. Armazena o resultado em:

   ```csharp
   HttpContext.Items["IsAuthenticated"]
   ```

Os endpoints utilizam essa informação para decidir quais dados retornar.

O mesmo endpoint `/products` responde de forma diferente dependendo do estado de autenticação do usuário.

---

# Cenários validados

| Cenário                                 | Resultado                                           |
| --------------------------------------- | --------------------------------------------------- |
| `GET /products` sem token               | `price: null` para todos os produtos ✅              |
| `POST /login` com `admin / 123`         | Retorna um token válido ✅                           |
| `GET /products` com `Bearer <token>`    | Retorna os preços (`350.00`, `180.00`, `1450.00`) ✅ |
| `POST /login` com credenciais inválidas | HTTP **401 Unauthorized** ✅                         |

---

# Como executar

A API deve estar em execução antes de iniciar o cliente Blazor.

## Terminal 1 — API

```bash
cd C:\Middleware\src\Api
dotnet run
```

API disponível em:

```
http://localhost:5042
```

---

## Terminal 2 — Blazor WebAssembly

```bash
cd C:\Middleware\src\Mockup
dotnet run
```

Aplicação disponível em:

```
http://localhost:5140
```

---

# Fluxo esperado

1. Abra `http://localhost:5140`.
2. A página inicial exibirá os produtos **sem os preços**.
3. Acesse **Login**.
4. Utilize:

```text
Usuário: admin
Senha:   123
```

5. Após autenticar, você será redirecionado para a página inicial e os preços passarão a ser exibidos.
6. Ao clicar em **Sair**, a aplicação retorna ao estado de visitante e os preços deixam de ser exibidos.

---

# Decisões de implementação

Para manter o projeto simples, foram adotadas algumas decisões:

* Os tokens são armazenados em memória utilizando um **GUID** (`TokenStore`), em vez de JWT.
* O cliente Blazor mantém o token apenas na memória da aba (não utiliza `localStorage` ou `sessionStorage`).
* Ao atualizar a página (`F5`), o usuário é desconectado automaticamente.

Essas escolhas foram feitas para simplificar a demonstração do funcionamento do middleware. Caso necessário, a implementação pode ser facilmente adaptada para utilizar JWT e persistência do token.
