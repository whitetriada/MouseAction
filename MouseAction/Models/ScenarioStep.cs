namespace MouseAction.Models;

public sealed class ScenarioStep
{
    public bool IsEnabled { get; set; } = true;

    public ScenarioStepType StepType { get; set; } = ScenarioStepType.Delay;

    public string PrimaryValue { get; set; } = string.Empty;

    public string SecondaryValue { get; set; } = string.Empty;

    public int DelayMilliseconds { get; set; } = 250;

    public int MouseX { get; set; } = -1;

    public int MouseY { get; set; } = -1;

    public string WorkingDirectory { get; set; } = string.Empty;

    public ScenarioStep Clone()
    {
        return new ScenarioStep
        {
            IsEnabled = IsEnabled,
            StepType = StepType,
            PrimaryValue = PrimaryValue,
            SecondaryValue = SecondaryValue,
            DelayMilliseconds = DelayMilliseconds,
            MouseX = MouseX,
            MouseY = MouseY,
            WorkingDirectory = WorkingDirectory
        };
    }
}
