namespace MouseAction.Models;

public sealed class MenuItemDefinition
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Title { get; set; } = "New Item";

    public string IconPath { get; set; } = string.Empty;

    public string ColorHex { get; set; } = "#4F8EF7";

    public bool IsEnabled { get; set; } = true;

    public MenuItemActionType ActionType { get; set; } = MenuItemActionType.InsertText;

    public string PrimaryValue { get; set; } = string.Empty;

    public string SecondaryValue { get; set; } = string.Empty;

    public string WorkingDirectory { get; set; } = string.Empty;

    public string ScenarioId { get; set; } = string.Empty;

    public MenuItemDefinition CloneWithNewId()
    {
        return new MenuItemDefinition
        {
            Id = Guid.NewGuid().ToString("N"),
            Title = $"{Title} Copy",
            IconPath = IconPath,
            ColorHex = ColorHex,
            IsEnabled = IsEnabled,
            ActionType = ActionType,
            PrimaryValue = PrimaryValue,
            SecondaryValue = SecondaryValue,
            WorkingDirectory = WorkingDirectory,
            ScenarioId = ScenarioId
        };
    }

    public override string ToString() => Title;
}
