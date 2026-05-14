using MouseAction.Models;

namespace MouseAction.Forms.Controls;

internal static class EditorDisplayFormatter
{
    public static string GetStepFriendlyName(ScenarioStepType stepType)
    {
        return stepType switch
        {
            ScenarioStepType.Delay => "Wait",
            ScenarioStepType.SendKeys => "Press shortcut",
            ScenarioStepType.MouseClick => "Mouse click",
            ScenarioStepType.LaunchProcess => "Open app",
            ScenarioStepType.InsertText => "Type text",
            ScenarioStepType.OpenUrl => "Open website",
            ScenarioStepType.RunCommand => "Run command",
            ScenarioStepType.CopyToClipboard => "Copy to clipboard",
            ScenarioStepType.PasteClipboard => "Paste clipboard",
            ScenarioStepType.ActivateWindow => "Focus window",
            _ => stepType.ToString()
        };
    }

    public static string GetStepCategory(ScenarioStepType stepType)
    {
        return stepType switch
        {
            ScenarioStepType.SendKeys or ScenarioStepType.InsertText => "Keyboard",
            ScenarioStepType.LaunchProcess or ScenarioStepType.RunCommand => "App / Process",
            ScenarioStepType.OpenUrl => "Browser",
            ScenarioStepType.CopyToClipboard or ScenarioStepType.PasteClipboard => "Clipboard",
            ScenarioStepType.Delay => "Timing",
            ScenarioStepType.ActivateWindow => "Window",
            ScenarioStepType.MouseClick => "Mouse",
            _ => "General"
        };
    }

    public static string GetStepGlyph(ScenarioStepType stepType)
    {
        return stepType switch
        {
            ScenarioStepType.Delay => "WT",
            ScenarioStepType.SendKeys => "KB",
            ScenarioStepType.MouseClick => "MS",
            ScenarioStepType.LaunchProcess => "AP",
            ScenarioStepType.InsertText => "TX",
            ScenarioStepType.OpenUrl => "WB",
            ScenarioStepType.RunCommand => "CM",
            ScenarioStepType.CopyToClipboard => "CP",
            ScenarioStepType.PasteClipboard => "PS",
            ScenarioStepType.ActivateWindow => "FW",
            _ => "ST"
        };
    }

    public static string BuildStepSummary(ScenarioStep step)
    {
        return step.StepType switch
        {
            ScenarioStepType.Delay => $"Wait {step.DelayMilliseconds} ms",
            ScenarioStepType.SendKeys => string.IsNullOrWhiteSpace(step.PrimaryValue)
                ? "Press a shortcut"
                : $"Press {FormatShortcut(step.PrimaryValue)}",
            ScenarioStepType.InsertText => string.IsNullOrWhiteSpace(step.PrimaryValue)
                ? "Type text"
                : $"Type {Quote(Shorten(step.PrimaryValue, 44))}",
            ScenarioStepType.LaunchProcess => string.IsNullOrWhiteSpace(step.PrimaryValue)
                ? "Open an app"
                : $"Open {FormatAppName(step.PrimaryValue)}",
            ScenarioStepType.OpenUrl => string.IsNullOrWhiteSpace(step.PrimaryValue)
                ? "Open a website"
                : $"Open website: {Shorten(step.PrimaryValue, 46)}",
            ScenarioStepType.RunCommand => string.IsNullOrWhiteSpace(step.PrimaryValue)
                ? "Run command"
                : $"Run command: {Shorten(step.PrimaryValue, 46)}",
            ScenarioStepType.CopyToClipboard => string.IsNullOrWhiteSpace(step.PrimaryValue)
                ? "Copy text to clipboard"
                : "Copy text to clipboard",
            ScenarioStepType.PasteClipboard => "Paste clipboard",
            ScenarioStepType.ActivateWindow => string.IsNullOrWhiteSpace(step.PrimaryValue)
                ? "Focus a window"
                : $"Focus window containing {Quote(Shorten(step.PrimaryValue, 34))}",
            ScenarioStepType.MouseClick => $"Mouse click ({NormalizeMouseButton(step.PrimaryValue)})",
            _ => "Scenario step"
        };
    }

    public static string GetActionFriendlyName(MenuItemActionType actionType)
    {
        return actionType switch
        {
            MenuItemActionType.None => "Choose action",
            MenuItemActionType.RunScenario => "Run scenario",
            MenuItemActionType.LaunchApplication => "Open app",
            MenuItemActionType.InsertText => "Type text",
            MenuItemActionType.SendShortcut => "Press shortcut",
            MenuItemActionType.RunCommand => "Run command",
            MenuItemActionType.OpenUrl => "Open website",
            _ => "Action"
        };
    }

    public static string BuildMenuItemSummary(MenuItemDefinition item, Func<string, ScenarioDefinition?>? scenarioResolver = null)
    {
        return item.ActionType switch
        {
            MenuItemActionType.RunScenario => scenarioResolver?.Invoke(item.ScenarioId) is { } scenario
                ? $"Runs scenario: {scenario.Name}"
                : "Runs scenario",
            MenuItemActionType.LaunchApplication => string.IsNullOrWhiteSpace(item.PrimaryValue)
                ? "Opens an app"
                : $"Opens: {FormatAppName(item.PrimaryValue)}",
            MenuItemActionType.InsertText => string.IsNullOrWhiteSpace(item.PrimaryValue)
                ? "Types predefined text"
                : $"Types {Quote(Shorten(item.PrimaryValue, 34))}",
            MenuItemActionType.SendShortcut => string.IsNullOrWhiteSpace(item.PrimaryValue)
                ? "Presses a shortcut"
                : $"Presses: {FormatShortcut(item.PrimaryValue)}",
            MenuItemActionType.RunCommand => string.IsNullOrWhiteSpace(item.PrimaryValue)
                ? "Runs command"
                : $"Runs command: {Shorten(item.PrimaryValue, 42)}",
            MenuItemActionType.OpenUrl => string.IsNullOrWhiteSpace(item.PrimaryValue)
                ? "Opens website"
                : $"Opens website: {Shorten(item.PrimaryValue, 38)}",
            _ => "No action selected"
        };
    }

    public static string GetActionGlyph(MenuItemActionType actionType)
    {
        return actionType switch
        {
            MenuItemActionType.RunScenario => "SC",
            MenuItemActionType.LaunchApplication => "AP",
            MenuItemActionType.InsertText => "TX",
            MenuItemActionType.SendShortcut => "KB",
            MenuItemActionType.RunCommand => "CM",
            MenuItemActionType.OpenUrl => "WB",
            _ => "AC"
        };
    }

    public static Color ParseColorHex(string? colorHex, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(colorHex))
        {
            return fallback;
        }

        try
        {
            return ColorTranslator.FromHtml(colorHex);
        }
        catch
        {
            return fallback;
        }
    }

    public static string NormalizeMouseButton(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? "Left"
            : char.ToUpperInvariant(value[0]) + value[1..].ToLowerInvariant();
    }

    public static string FormatShortcut(string? shortcut)
    {
        if (string.IsNullOrWhiteSpace(shortcut))
        {
            return "shortcut";
        }

        return shortcut.Trim() switch
        {
            "^s" => "Ctrl+S",
            "^+v" => "Ctrl+Shift+V",
            "^v" => "Ctrl+V",
            "^c" => "Ctrl+C",
            "^x" => "Ctrl+X",
            "^z" => "Ctrl+Z",
            "^y" => "Ctrl+Y",
            "{ENTER}" => "Enter",
            "{ESC}" => "Esc",
            "{TAB}" => "Tab",
            _ => shortcut.Trim()
        };
    }

    public static string FormatAppName(string? pathOrCommand)
    {
        if (string.IsNullOrWhiteSpace(pathOrCommand))
        {
            return "app";
        }

        var value = pathOrCommand.Trim();
        if (value.Contains(Path.DirectorySeparatorChar) || value.Contains(Path.AltDirectorySeparatorChar) || value.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            var fileName = Path.GetFileNameWithoutExtension(value);
            if (!string.IsNullOrWhiteSpace(fileName))
            {
                return HumanizeToken(fileName);
            }
        }

        return value switch
        {
            "notepad.exe" => "Notepad",
            "cmd.exe" => "Command Prompt",
            "powershell.exe" => "PowerShell",
            _ => value
        };
    }

    public static string Quote(string value) => $"\"{value}\"";

    public static string Shorten(string value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        return value.Length <= maxLength ? value : $"{value[..Math.Max(0, maxLength - 3)]}...";
    }

    private static string HumanizeToken(string token)
    {
        var normalized = token.Replace('-', ' ').Replace('_', ' ');
        return string.Join(" ", normalized
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(part => char.ToUpperInvariant(part[0]) + part[1..]));
    }
}
