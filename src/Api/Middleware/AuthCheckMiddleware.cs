using Api.Auth;

namespace Api.Middleware;

/// <summary>
/// O coração do exemplo.
///
/// Este middleware roda ANTES dos endpoints e faz UMA coisa: olha o header
/// "Authorization: Bearer &lt;token&gt;", pergunta ao <see cref="TokenStore"/> se o
/// token é válido e grava o resultado em <c>HttpContext.Items["IsAuthenticated"]</c>.
///
/// Os endpoints (ex.: /products) leem esse flag para decidir se entregam o
/// preço ou não. Ou seja: a verificação fica centralizada aqui, no middleware,
/// e os dados são entregues "de acordo com ela".
/// </summary>
public class AuthCheckMiddleware
{
    public const string IsAuthenticatedKey = "IsAuthenticated";

    private readonly RequestDelegate _next;

    public AuthCheckMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, TokenStore tokens)
    {
        string? token = null;

        var header = context.Request.Headers.Authorization.ToString();
        if (!string.IsNullOrWhiteSpace(header) && header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            token = header["Bearer ".Length..].Trim();
        }

        context.Items[IsAuthenticatedKey] = tokens.IsValid(token);

        await _next(context);
    }
}
