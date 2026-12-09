namespace SaborDaVila.Api.Menu;

public record MenuItem(
    Guid Id,
    string Name,
    long PriceCents,
    string Category,
    string? PhotoUrl,
    bool Active,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

public record MenuItemInput(
    string Name,
    long PriceCents,
    string Category
)
{
    private static readonly HashSet<string> ValidCategories = new() { "Lanches", "Bebidas", "Sobremesas", "Pizzas", "Prato Feito", "Massas"};

    public MenuItemInput Normalized() => this with { Name = Name?.Trim() ?? "", Category = Category?.Trim() ?? "" };

    public string? Validate()
    {
        if(string.IsNullOrWhiteSpace(Name))
            return "name is required";
        if(PriceCents < 0)
            return "price cannot be negative";
        if(!ValidCategories.Contains(Category))
            return "invalid category";
        return null;
    }
}