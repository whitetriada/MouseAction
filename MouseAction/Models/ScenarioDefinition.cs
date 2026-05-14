namespace MouseAction.Models;

public sealed class ScenarioDefinition
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Name { get; set; } = "New Scenario";

    public string Description { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public bool IsEnabled { get; set; } = true;

    public List<ScenarioStep> Steps { get; set; } = [];

    public ScenarioDefinition CloneWithNewId()
    {
        return new ScenarioDefinition
        {
            Id = Guid.NewGuid().ToString("N"),
            Name = $"{Name} Copy",
            Description = Description,
            Category = Category,
            IsEnabled = IsEnabled,
            Steps = Steps.Select(step => step.Clone()).ToList()
        };
    }

    public override string ToString() => Name;
}
