using System.Text.Json;
using System.Text.Json.Serialization;
using MouseAction.Models;

namespace MouseAction.Services;

public sealed class ConfigService
{
    private readonly JsonSerializerOptions _serializerOptions = new()
    {
        WriteIndented = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public ConfigService()
    {
        _serializerOptions.Converters.Add(new JsonStringEnumConverter());
    }

    public string ConfigDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MouseAction");

    public string ConfigPath => Path.Combine(ConfigDirectory, "config.json");

    public string BackupConfigPath => Path.Combine(ConfigDirectory, "config.backup.json");

    public AppConfiguration Load()
    {
        Directory.CreateDirectory(ConfigDirectory);

        if (File.Exists(ConfigPath))
        {
            try
            {
                return LoadFromFile(ConfigPath);
            }
            catch
            {
                ArchiveCorruptFile(ConfigPath);
            }
        }

        if (File.Exists(BackupConfigPath))
        {
            try
            {
                return LoadFromFile(BackupConfigPath);
            }
            catch
            {
                ArchiveCorruptFile(BackupConfigPath);
            }
        }

        var fallbackConfig = CreateDefaultConfiguration();

        if (!File.Exists(ConfigPath) && !File.Exists(BackupConfigPath))
        {
            Save(fallbackConfig);
        }

        return fallbackConfig;
    }

    public void Save(AppConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        Directory.CreateDirectory(ConfigDirectory);
        var json = JsonSerializer.Serialize(configuration, _serializerOptions);
        var tempPath = Path.Combine(ConfigDirectory, $"config.{Guid.NewGuid():N}.tmp");
        File.WriteAllText(tempPath, json);

        try
        {
            if (File.Exists(ConfigPath))
            {
                // File.Replace keeps the previous known-good config as a backup before swapping in the new file.
                File.Replace(tempPath, ConfigPath, BackupConfigPath, true);
            }
            else
            {
                File.Move(tempPath, ConfigPath, true);

                if (!File.Exists(BackupConfigPath))
                {
                    File.Copy(ConfigPath, BackupConfigPath, true);
                }
            }
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    private static void EnsureMinimumConfiguration(AppConfiguration configuration)
    {
        configuration.GlobalHotkey ??= HotkeyDefinition.Default();
        configuration.Menus ??= [];
        configuration.Scenarios ??= [];

        if (configuration.Menus.Count == 0)
        {
            var fallback = CreateDefaultConfiguration();
            configuration.Menus = fallback.Menus;
            configuration.Scenarios = fallback.Scenarios;
            configuration.DefaultMenuId = fallback.DefaultMenuId;
        }

        if (string.IsNullOrWhiteSpace(configuration.DefaultMenuId))
        {
            configuration.DefaultMenuId = configuration.Menus[0].Id;
        }
    }

    public static AppConfiguration CreateDefaultConfiguration()
    {
        var scenario = new ScenarioDefinition
        {
            Id = "quick-note-scenario",
            Name = "Quick Note Scenario",
            Description = "Open Notepad, wait, type text, then trigger Save.",
            Steps =
            [
                new ScenarioStep
                {
                    StepType = ScenarioStepType.LaunchProcess,
                    PrimaryValue = "notepad.exe"
                },
                new ScenarioStep
                {
                    StepType = ScenarioStepType.Delay,
                    DelayMilliseconds = 500
                },
                new ScenarioStep
                {
                    StepType = ScenarioStepType.InsertText,
                    PrimaryValue = "Quick note created by MouseAction."
                },
                new ScenarioStep
                {
                    StepType = ScenarioStepType.Delay,
                    DelayMilliseconds = 200
                },
                new ScenarioStep
                {
                    StepType = ScenarioStepType.SendKeys,
                    PrimaryValue = "^s"
                }
            ]
        };

        var menu = new MenuDefinition
        {
            Id = "quick-actions",
            Name = "Quick Actions",
            Items =
            [
                new MenuItemDefinition
                {
                    Id = "open-notepad",
                    Title = "Open Notepad",
                    ColorHex = "#4CAF50",
                    ActionType = MenuItemActionType.LaunchApplication,
                    PrimaryValue = "notepad.exe"
                },
                new MenuItemDefinition
                {
                    Id = "insert-text",
                    Title = "Insert Greeting",
                    ColorHex = "#1E88E5",
                    ActionType = MenuItemActionType.InsertText,
                    PrimaryValue = "Hello from MouseAction!"
                },
                new MenuItemDefinition
                {
                    Id = "run-scenario",
                    Title = "Quick Note",
                    ColorHex = "#FB8C00",
                    ActionType = MenuItemActionType.RunScenario,
                    ScenarioId = scenario.Id
                }
            ]
        };

        return new AppConfiguration
        {
            GlobalHotkey = HotkeyDefinition.Default(),
            DefaultMenuId = menu.Id,
            Menus = [menu],
            Scenarios = [scenario]
        };
    }

    private AppConfiguration LoadFromFile(string path)
    {
        var json = File.ReadAllText(path);
        var config = JsonSerializer.Deserialize<AppConfiguration>(json, _serializerOptions);

        if (config is null)
        {
            throw new InvalidOperationException($"Configuration file '{path}' is empty.");
        }

        EnsureMinimumConfiguration(config);
        return config;
    }

    private static void ArchiveCorruptFile(string path)
    {
        if (!File.Exists(path))
        {
            return;
        }

        var directory = Path.GetDirectoryName(path) ?? AppContext.BaseDirectory;
        var fileNameWithoutExtension = Path.GetFileNameWithoutExtension(path);
        var extension = Path.GetExtension(path);
        var archivedPath = Path.Combine(
            directory,
            $"{fileNameWithoutExtension}.corrupt-{DateTime.Now:yyyyMMddHHmmss}{extension}");

        File.Move(path, archivedPath, true);
    }
}
