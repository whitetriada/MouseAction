using System.Diagnostics;
using System.Text;
using MouseAction.Interop;

namespace MouseAction.Services;

internal static class ExecutionUtilities
{
    public static async Task BringTargetWindowToFrontAsync(IntPtr targetWindow)
    {
        if (targetWindow == IntPtr.Zero)
        {
            return;
        }

        NativeMethods.ShowWindow(targetWindow, NativeMethods.SW_RESTORE);
        NativeMethods.SetForegroundWindow(targetWindow);
        await Task.Delay(60);
    }

    public static async Task SendShortcutAsync(string sendKeysValue, IntPtr targetWindow)
    {
        if (string.IsNullOrWhiteSpace(sendKeysValue))
        {
            return;
        }

        await BringTargetWindowToFrontAsync(targetWindow);
        SendKeys.SendWait(sendKeysValue);
    }

    public static async Task SendTextAsync(string text, IntPtr targetWindow)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        await BringTargetWindowToFrontAsync(targetWindow);
        SendKeys.SendWait(EscapeSendKeysText(text));
    }

    public static void CopyToClipboard(string text)
    {
        Clipboard.SetText(text ?? string.Empty);
    }

    public static async Task PasteClipboardAsync(IntPtr targetWindow)
    {
        await SendShortcutAsync("^v", targetWindow);
    }

    public static Process? LaunchProcess(string fileName, string? arguments, string? workingDirectory)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return null;
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments ?? string.Empty,
            UseShellExecute = true
        };

        if (!string.IsNullOrWhiteSpace(workingDirectory))
        {
            startInfo.WorkingDirectory = workingDirectory;
        }

        return Process.Start(startInfo);
    }

    public static async Task<IntPtr> WaitForMainWindowAsync(Process process, int timeoutMilliseconds = 5000, int pollIntervalMilliseconds = 100)
    {
        ArgumentNullException.ThrowIfNull(process);

        try
        {
            if (!process.HasExited)
            {
                process.WaitForInputIdle(Math.Min(timeoutMilliseconds, 1000));
            }
        }
        catch (InvalidOperationException)
        {
        }
        catch (NotSupportedException)
        {
        }

        var stopwatch = Stopwatch.StartNew();

        while (stopwatch.ElapsedMilliseconds < timeoutMilliseconds)
        {
            process.Refresh();

            if (process.HasExited)
            {
                return IntPtr.Zero;
            }

            if (process.MainWindowHandle != IntPtr.Zero)
            {
                return process.MainWindowHandle;
            }

            await Task.Delay(pollIntervalMilliseconds);
        }

        process.Refresh();
        return process.HasExited ? IntPtr.Zero : process.MainWindowHandle;
    }

    public static void OpenUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return;
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = url,
            UseShellExecute = true
        });
    }

    public static Process? RunCommand(string command, string? argumentsOrShell, string? workingDirectory)
    {
        if (string.IsNullOrWhiteSpace(command))
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(argumentsOrShell) && !IsKnownShell(argumentsOrShell))
        {
            try
            {
                var directStartInfo = new ProcessStartInfo
                {
                    FileName = command,
                    Arguments = argumentsOrShell,
                    UseShellExecute = true
                };

                if (!string.IsNullOrWhiteSpace(workingDirectory))
                {
                    directStartInfo.WorkingDirectory = workingDirectory;
                }

                return Process.Start(directStartInfo);
            }
            catch (System.ComponentModel.Win32Exception)
            {
                command = $"{command} {argumentsOrShell}".Trim();
            }
            catch (FileNotFoundException)
            {
                command = $"{command} {argumentsOrShell}".Trim();
            }
        }

        var normalizedShell = string.IsNullOrWhiteSpace(argumentsOrShell)
            ? "powershell"
            : argumentsOrShell.Trim().ToLowerInvariant();

        ProcessStartInfo startInfo;

        if (normalizedShell is "cmd" or "cmd.exe")
        {
            startInfo = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/C {command}",
                UseShellExecute = false,
                CreateNoWindow = true
            };
        }
        else if (normalizedShell is "pwsh" or "pwsh.exe")
        {
            startInfo = new ProcessStartInfo
            {
                FileName = "pwsh.exe",
                Arguments = $"-NoProfile -Command \"{command}\"",
                UseShellExecute = false,
                CreateNoWindow = true
            };
        }
        else
        {
            startInfo = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -Command \"{command}\"",
                UseShellExecute = false,
                CreateNoWindow = true
            };
        }

        if (!string.IsNullOrWhiteSpace(workingDirectory))
        {
            startInfo.WorkingDirectory = workingDirectory;
        }

        return Process.Start(startInfo);
    }

    private static bool IsKnownShell(string value)
    {
        var normalizedValue = value.Trim().ToLowerInvariant();
        return normalizedValue is "cmd" or "cmd.exe" or "powershell" or "powershell.exe" or "pwsh" or "pwsh.exe";
    }

    public static void MouseClick(string button, int x, int y)
    {
        if (x >= 0 && y >= 0)
        {
            NativeMethods.SetCursorPos(x, y);
            Thread.Sleep(40);
        }

        var normalizedButton = string.IsNullOrWhiteSpace(button)
            ? "left"
            : button.Trim().ToLowerInvariant();

        var downFlag = NativeMethods.MOUSEEVENTF_LEFTDOWN;
        var upFlag = NativeMethods.MOUSEEVENTF_LEFTUP;

        if (normalizedButton == "right")
        {
            downFlag = NativeMethods.MOUSEEVENTF_RIGHTDOWN;
            upFlag = NativeMethods.MOUSEEVENTF_RIGHTUP;
        }
        else if (normalizedButton == "middle")
        {
            downFlag = NativeMethods.MOUSEEVENTF_MIDDLEDOWN;
            upFlag = NativeMethods.MOUSEEVENTF_MIDDLEUP;
        }

        NativeMethods.mouse_event(downFlag, 0, 0, 0, UIntPtr.Zero);
        NativeMethods.mouse_event(upFlag, 0, 0, 0, UIntPtr.Zero);
    }

    public static bool TryActivateWindowByTitle(string titleFragment, out IntPtr handle)
    {
        var matchedHandle = IntPtr.Zero;
        handle = IntPtr.Zero;

        if (string.IsNullOrWhiteSpace(titleFragment))
        {
            return false;
        }

        NativeMethods.EnumWindows((windowHandle, _) =>
        {
            if (!NativeMethods.IsWindowVisible(windowHandle))
            {
                return true;
            }

            var titleLength = NativeMethods.GetWindowTextLength(windowHandle);
            if (titleLength <= 0)
            {
                return true;
            }

            var builder = new StringBuilder(titleLength + 1);
            NativeMethods.GetWindowText(windowHandle, builder, builder.Capacity);
            var title = builder.ToString();

            if (!title.Contains(titleFragment, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            matchedHandle = windowHandle;
            NativeMethods.ShowWindow(windowHandle, NativeMethods.SW_RESTORE);
            NativeMethods.SetForegroundWindow(windowHandle);
            return false;
        }, IntPtr.Zero);

        handle = matchedHandle;
        return handle != IntPtr.Zero;
    }

    private static string EscapeSendKeysText(string text)
    {
        var builder = new StringBuilder(text.Length);

        foreach (var character in text)
        {
            switch (character)
            {
                case '+':
                case '^':
                case '%':
                case '~':
                case '(':
                case ')':
                case '[':
                case ']':
                case '{':
                case '}':
                    builder.Append('{').Append(character).Append('}');
                    break;
                case '\r':
                    break;
                case '\n':
                    builder.Append("{ENTER}");
                    break;
                default:
                    builder.Append(character);
                    break;
            }
        }

        return builder.ToString();
    }
}
