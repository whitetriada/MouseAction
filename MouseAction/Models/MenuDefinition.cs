namespace MouseAction.Models;

public sealed class MenuDefinition
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Name { get; set; } = "New Menu";

    public bool IsEnabled { get; set; } = true;

    public List<MenuItemDefinition> Items { get; set; } = [];

    public MenuDefinition CloneWithNewId()
    {
        return new MenuDefinition
        {
            Id = Guid.NewGuid().ToString("N"),
            Name = $"{Name} Copy",
            IsEnabled = IsEnabled,
            Items = Items.Select(item => item.CloneWithNewId()).ToList()
        };
    }

    public override string ToString() => Name;
}
