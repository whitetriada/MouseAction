using MouseAction.Models;

namespace MouseAction.Forms.Templates;

internal sealed record ScenarioTemplateSeed
{
    public required string Key { get; init; }

    public required string Name { get; init; }

    public required string Description { get; init; }

    public required string Category { get; init; }

    public required string AccentColorHex { get; init; }

    public IReadOnlyList<string> Tags { get; init; } = [];

    public IReadOnlyList<ScenarioStep> Steps { get; init; } = [];

    public ScenarioDefinition CreateScenario()
    {
        return new ScenarioDefinition
        {
            Name = Name,
            Description = Description,
            Category = Category,
            IsEnabled = true,
            Steps = Steps.Select(step => step.Clone()).ToList()
        };
    }
}

internal static class ScenarioTemplateCatalog
{
    public static IReadOnlyList<ScenarioTemplateSeed> Templates { get; } =
    [
        new ScenarioTemplateSeed
        {
            Key = "work-mode",
            Name = "Work Mode",
            Description = "Open a fresh note for priorities and copy a status message so you can drop into focused work fast.",
            Category = "Work",
            AccentColorHex = "#4F8EF7",
            Tags = ["Popular", "Focus", "Notes"],
            Steps =
            [
                new ScenarioStep { StepType = ScenarioStepType.LaunchProcess, PrimaryValue = "notepad.exe" },
                new ScenarioStep { StepType = ScenarioStepType.Delay, DelayMilliseconds = 500 },
                new ScenarioStep { StepType = ScenarioStepType.InsertText, PrimaryValue = "Top priorities for today:\n1. \n2. \n3. " },
                new ScenarioStep { StepType = ScenarioStepType.CopyToClipboard, PrimaryValue = "Heads-down mode for the next block. I will check back in soon." }
            ]
        },
        new ScenarioTemplateSeed
        {
            Key = "meeting-setup",
            Name = "Meeting Setup",
            Description = "Open your calendar, create a note page, and pre-fill a lightweight meeting template.",
            Category = "Meetings",
            AccentColorHex = "#E85D75",
            Tags = ["Popular", "Work", "Notes"],
            Steps =
            [
                new ScenarioStep { StepType = ScenarioStepType.OpenUrl, PrimaryValue = "https://calendar.google.com" },
                new ScenarioStep { StepType = ScenarioStepType.LaunchProcess, PrimaryValue = "notepad.exe" },
                new ScenarioStep { StepType = ScenarioStepType.Delay, DelayMilliseconds = 500 },
                new ScenarioStep { StepType = ScenarioStepType.InsertText, PrimaryValue = "Meeting notes\n\nAttendees:\nAgenda:\nDecisions:\nFollow-ups:" }
            ]
        },
        new ScenarioTemplateSeed
        {
            Key = "quick-note",
            Name = "Quick Note",
            Description = "Launch Notepad, type a starter note, and trigger save so the capture flow is ready immediately.",
            Category = "Notes",
            AccentColorHex = "#FB8C00",
            Tags = ["Popular", "Capture", "Writing"],
            Steps =
            [
                new ScenarioStep { StepType = ScenarioStepType.LaunchProcess, PrimaryValue = "notepad.exe" },
                new ScenarioStep { StepType = ScenarioStepType.Delay, DelayMilliseconds = 500 },
                new ScenarioStep { StepType = ScenarioStepType.InsertText, PrimaryValue = "Quick note created by MouseAction.\n" },
                new ScenarioStep { StepType = ScenarioStepType.SendKeys, PrimaryValue = "^s" }
            ]
        },
        new ScenarioTemplateSeed
        {
            Key = "netflix-break",
            Name = "Netflix Break",
            Description = "Queue a quick break routine by copying a short status update and opening Netflix in the browser.",
            Category = "Break",
            AccentColorHex = "#7E57C2",
            Tags = ["Streaming", "Chill", "Break"],
            Steps =
            [
                new ScenarioStep { StepType = ScenarioStepType.CopyToClipboard, PrimaryValue = "Taking a short break. Back in 15 minutes." },
                new ScenarioStep { StepType = ScenarioStepType.OpenUrl, PrimaryValue = "https://www.netflix.com" }
            ]
        },
        new ScenarioTemplateSeed
        {
            Key = "dev-startup",
            Name = "Dev Startup",
            Description = "Open a terminal, print a starter message, and load GitHub so coding tools are ready in one trigger.",
            Category = "Coding",
            AccentColorHex = "#4CAF50",
            Tags = ["Popular", "Terminal", "Browser"],
            Steps =
            [
                new ScenarioStep { StepType = ScenarioStepType.LaunchProcess, PrimaryValue = "cmd.exe" },
                new ScenarioStep { StepType = ScenarioStepType.Delay, DelayMilliseconds = 500 },
                new ScenarioStep { StepType = ScenarioStepType.InsertText, PrimaryValue = "echo Ready to code" },
                new ScenarioStep { StepType = ScenarioStepType.SendKeys, PrimaryValue = "{ENTER}" },
                new ScenarioStep { StepType = ScenarioStepType.OpenUrl, PrimaryValue = "https://github.com" }
            ]
        },
        new ScenarioTemplateSeed
        {
            Key = "research-sprint",
            Name = "Research Sprint",
            Description = "Open a browser page, create a scratchpad, and seed a short checklist for collecting links and notes.",
            Category = "Research",
            AccentColorHex = "#546E7A",
            Tags = ["Browser", "Work", "Notes"],
            Steps =
            [
                new ScenarioStep { StepType = ScenarioStepType.OpenUrl, PrimaryValue = "https://www.google.com" },
                new ScenarioStep { StepType = ScenarioStepType.LaunchProcess, PrimaryValue = "notepad.exe" },
                new ScenarioStep { StepType = ScenarioStepType.Delay, DelayMilliseconds = 500 },
                new ScenarioStep { StepType = ScenarioStepType.InsertText, PrimaryValue = "Research sprint\n\nQuestions:\nUseful links:\nNotes:" }
            ]
        }
    ];
}
