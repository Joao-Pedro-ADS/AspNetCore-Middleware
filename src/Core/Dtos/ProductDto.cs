namespace Core.Dtos;

/// <summary>
/// DTO devolvido pela rota /products.
/// O preço é anulável de propósito: usuário NÃO logado recebe Price = null.
/// </summary>
public class ProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal? Price { get; set; }
}
