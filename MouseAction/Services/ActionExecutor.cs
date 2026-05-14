using MouseAction.Models;

namespace MouseAction.Services;

public sealed class ActionExecutor
{
    private readonly Func<string, ScenarioDefinition?> _scenarioResolver;
    private readonly ScenarioExecutor _scenarioExecutor = new();

    public ActionExecutor(Func<string, ScenarioDefinition?> scenarioResolver)
    {
        _scenarioResolver = scenarioResolver;
    }

    public async Task ExecuteAsync(MenuItemDefinition item, IntPtr targetWindow = default)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (!item.IsEnabled)
        {
            return;
        }

        switch (item.ActionType)
        {
            case MenuItemActionType.SendShortcut:
                await ExecutionUtilities.SendShortcutAsync(item.PrimaryValue, targetWindow);
                break;

            case MenuItemActionType.InsertText:
                await ExecutionUtilities.SendTextAsync(item.PrimaryValue, targetWindow);
                break;

            case MenuItemActionType.LaunchApplication:
                ExecutionUtilities.LaunchProcess(item.PrimaryValue, item.SecondaryValue, item.WorkingDirectory);
                break;

            case MenuItemActionType.RunCommand:
                ExecutionUtilities.RunCommand(item.PrimaryValue, item.SecondaryValue, item.WorkingDirectory);
                break;

            case MenuItemActionType.OpenUrl:
                ExecutionUtilities.OpenUrl(item.PrimaryValue);
                break;

            case MenuItemActionType.RunScenario:
            {
                var scenario = _scenarioResolver(item.ScenarioId);
                if (scenario is not null && scenario.IsEnabled)
                {
                    await _scenarioExecutor.ExecuteAsync(scenario, targetWindow);
                }

                break;
            }
        }
    }
}
