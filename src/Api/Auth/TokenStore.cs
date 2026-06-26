using System.Collections.Concurrent;

namespace Api.Auth;

/// <summary>
/// "Banco" de autenticação em memória (sem PG, só para o exemplo).
/// Valida credenciais no login e guarda os tokens emitidos para o
/// middleware conferir depois.
/// </summary>
public class TokenStore
{
    // Usuário fixo de demonstração.
    private const string DemoUser = "admin";
    private const string DemoPassword = "123";

    private readonly ConcurrentDictionary<string, string> _tokens = new();

    /// <summary>Confere usuário/senha e, se válido, emite e guarda um token.</summary>
    public string? Login(string username, string password)
    {
        if (username == DemoUser && password == DemoPassword)
        {
            var token = Guid.NewGuid().ToString("N");
            _tokens[token] = username;
            return token;
        }

        return null;
    }

    /// <summary>Usado pelo middleware: o token existe / continua válido?</summary>
    public bool IsValid(string? token)
        => !string.IsNullOrWhiteSpace(token) && _tokens.ContainsKey(token);
}
