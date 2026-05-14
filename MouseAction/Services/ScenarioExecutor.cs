using MouseAction.Models;

namespace MouseAction.Services;

public sealed class ScenarioExecutor
{
    public async Task ExecuteAsync(ScenarioDefinition scenario, IntPtr targetWindow = default)
    {
        ArgumentNullException.ThrowIfNull(scenario);

        var currentTargetWindow = targetWindow;

        foreach (var step in scenario.Steps.Where(step => step.IsEnabled))
        {
            currentTargetWindow = await ExecuteStepAsync(step, currentTargetWindow);
        }
    }

    private static async Task<IntPtr> ExecuteStepAsync(ScenarioStep step, IntPtr currentTargetWindow)
    {
        switch (step.StepType)
        {
            case ScenarioStepType.Delay:
                await Task.Delay(Math.Max(0, step.DelayMilliseconds));
                break;

            case ScenarioStepType.SendKeys:
                await ExecutionUtilities.SendShortcutAsync(step.PrimaryValue, currentTargetWindow);
                break;

            case ScenarioStepType.MouseClick:
                ExecutionUtilities.MouseClick(step.PrimaryValue, step.MouseX, step.MouseY);
                break;

            case ScenarioStepType.LaunchProcess:
            {
                var process = ExecutionUtilities.LaunchProcess(step.PrimaryValue, step.SecondaryValue, step.WorkingDirectory);

                if (process is not null)
                {
                    var launchedWindow = await ExecutionUtilities.WaitForMainWindowAsync(process);
                    if (launchedWindow == IntPtr.Zero)
                    {
                        throw new InvalidOperationException(
                            $"Process '{step.PrimaryValue}' did not create a main window within the timeout.");
                    }

                    currentTargetWindow = launchedWindow;
                    await ExecutionUtilities.BringTargetWindowToFrontAsync(currentTargetWindow);
                }

                break;
            }

            case ScenarioStepType.InsertText:
                await ExecutionUtilities.SendTextAsync(step.PrimaryValue, currentTargetWindow);
                break;

            case ScenarioStepType.OpenUrl:
                ExecutionUtilities.OpenUrl(step.PrimaryValue);
                break;

            case ScenarioStepType.RunCommand:
                ExecutionUtilities.RunCommand(step.PrimaryValue, step.SecondaryValue, step.WorkingDirectory);
                break;

            case ScenarioStepType.CopyToClipboard:
                ExecutionUtilities.CopyToClipboard(step.PrimaryValue);
                break;

            case ScenarioStepType.PasteClipboard:
                await ExecutionUtilities.PasteClipboardAsync(currentTargetWindow);
                break;

            case ScenarioStepType.ActivateWindow:
                if (ExecutionUtilities.TryActivateWindowByTitle(step.PrimaryValue, out var handle))
                {
                    currentTargetWindow = handle;
                    await Task.Delay(60);
                }

                break;
        }

        return currentTargetWindow;
    }
}
