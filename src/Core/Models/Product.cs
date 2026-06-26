namespace Core.Models;

/// <summary>
/// Produto como ele existe "no servidor": sempre tem preço.
/// Quem decide se o preço sai na resposta é a API (via middleware).
/// </summary>
public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
}
