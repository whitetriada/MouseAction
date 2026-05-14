namespace MouseAction.Models;

public sealed class AppConfiguration
{
    public HotkeyDefinition GlobalHotkey { get; set; } = HotkeyDefinition.Default();

    public string DefaultMenuId { get; set; } = "quick-actions";

    public List<MenuDefinition> Menus { get; set; } = [];

    public List<ScenarioDefinition> Scenarios { get; set; } = [];

    public MenuDefinition? GetDefaultMenu()
    {
        return Menus.FirstOrDefault(menu => menu.Id == DefaultMenuId)
            ?? Menus.FirstOrDefault();
    }
}
