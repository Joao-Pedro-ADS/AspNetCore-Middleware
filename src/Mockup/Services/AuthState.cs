namespace Mockup.Services;

/// <summary>
/// Guarda o token na memória do app Blazor enquanto a aba estiver aberta.
/// (Sem localStorage para manter o exemplo mínimo.)
/// </summary>
public class AuthState
{
    public string? Token { get; private set; }

    public bool IsLoggedIn => !string.IsNullOrWhiteSpace(Token);

    public event Action? OnChange;

    public void SetToken(string token)
    {
        Token = token;
        OnChange?.Invoke();
    }

    public void Logout()
    {
        Token = null;
        OnChange?.Invoke();
    }
}
