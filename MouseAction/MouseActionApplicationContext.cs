using MouseAction.Forms;
using MouseAction.Interop;
using MouseAction.Models;
using MouseAction.Services;

namespace MouseAction;

internal sealed class MouseActionApplicationContext : ApplicationContext
{
    private readonly ConfigService _configService = new();
    private readonly HotkeyManager _hotkeyManager = new();
    private readonly NotifyIcon _notifyIcon;
    private readonly ActionExecutor _actionExecutor;
    private AppConfiguration _configuration;
    private HotkeyDefinition _activeHotkey = HotkeyDefinition.Default();
    private MainForm? _mainForm;
    private RadialMenuForm? _radialMenuForm;
    private IntPtr _previousForegroundWindow;
    private bool _isExiting;

    public MouseActionApplicationContext()
    {
        _configuration = _configService.Load();
        _actionExecutor = new ActionExecutor(ResolveScenarioById);
        _hotkeyManager.HotkeyPressed += HotkeyManager_HotkeyPressed;
        RegisterConfiguredHotkey();
        _notifyIcon = CreateNotifyIcon();
    }

    private NotifyIcon CreateNotifyIcon()
    {
        var trayMenu = new ContextMenuStrip();
        trayMenu.Items.Add("Open Editor", null, (_, _) => ShowEditor());
        trayMenu.Items.Add("Open Wheel", null, (_, _) => OpenWheelFromCursor());
        trayMenu.Items.Add("Settings", null, (_, _) => ShowEditor(openSettings: true));
        trayMenu.Items.Add(new ToolStripSeparator());
        trayMenu.Items.Add("Exit", null, (_, _) => ExitApplication());

        var notifyIcon = new NotifyIcon
        {
            Text = "MouseAction",
            Icon = SystemIcons.Application,
            Visible = true,
            ContextMenuStrip = trayMenu
        };

        notifyIcon.DoubleClick += (_, _) => ShowEditor();
        return notifyIcon;
    }

    private void RegisterConfiguredHotkey()
    {
        var desiredHotkey = _configuration.GlobalHotkey ?? HotkeyDefinition.Default();

        try
        {
            _hotkeyManager.Register(desiredHotkey);
            _activeHotkey = desiredHotkey.Clone();
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"Unable to register the requested hotkey.\n\n{exception.Message}",
                "MouseAction",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);

            _activeHotkey = _hotkeyManager.CurrentHotkey.Clone();
            _configuration.GlobalHotkey = _activeHotkey.Clone();
        }
    }

    private void HotkeyManager_HotkeyPressed(object? sender, EventArgs e)
    {
        OpenWheelFromCursor();
    }

    private void ShowEditor(bool openSettings = false)
    {
        if (_mainForm is null || _mainForm.IsDisposed)
        {
            _mainForm = new MainForm(_configuration, _configService.ConfigPath, SaveConfiguration, OpenWheelFromCursor);
            _mainForm.FormClosing += MainForm_FormClosing;
        }

        _mainForm.RefreshFromConfiguration();
        _mainForm.Show();
        _mainForm.WindowState = FormWindowState.Normal;
        _mainForm.BringToFront();

        if (openSettings)
        {
            _mainForm.OpenSettingsTab();
        }
    }

    private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (_isExiting)
        {
            return;
        }

        e.Cancel = true;
        SaveConfiguration();
        _mainForm?.Hide();
    }

    private void OpenWheelFromCursor()
    {
        var menu = _configuration.GetDefaultMenu();

        if (menu is null || !menu.IsEnabled)
        {
            ShowEditor();
            return;
        }

        if (_radialMenuForm is not null && !_radialMenuForm.IsDisposed)
        {
            _radialMenuForm.BeginDismiss();
            return;
        }

        _previousForegroundWindow = NativeMethods.GetForegroundWindow();
        _radialMenuForm = new RadialMenuForm(menu, NativeMethods.GetCursorPosition());
        _radialMenuForm.MenuItemInvoked += RadialMenuForm_MenuItemInvoked;
        _radialMenuForm.FormClosed += RadialMenuForm_FormClosed;
        _radialMenuForm.Show();
        _radialMenuForm.Activate();
    }

    private async void RadialMenuForm_MenuItemInvoked(object? sender, MenuItemDefinition item)
    {
        try
        {
            await _actionExecutor.ExecuteAsync(item, _previousForegroundWindow);
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"Action execution failed.\n\n{exception.Message}",
                "MouseAction",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void RadialMenuForm_FormClosed(object? sender, FormClosedEventArgs e)
    {
        if (_radialMenuForm is not null)
        {
            _radialMenuForm.MenuItemInvoked -= RadialMenuForm_MenuItemInvoked;
            _radialMenuForm.FormClosed -= RadialMenuForm_FormClosed;
            _radialMenuForm = null;
        }
    }

    private void SaveConfiguration()
    {
        NormalizeConfiguration();
        _configService.Save(_configuration);
        RegisterConfiguredHotkey();
        _mainForm?.RefreshFromConfiguration();
    }

    private void NormalizeConfiguration()
    {
        _configuration.GlobalHotkey ??= HotkeyDefinition.Default();
        _configuration.Menus ??= [];
        _configuration.Scenarios ??= [];

        foreach (var menu in _configuration.Menus)
        {
            menu.Id = string.IsNullOrWhiteSpace(menu.Id) ? Guid.NewGuid().ToString("N") : menu.Id;
            menu.Name = string.IsNullOrWhiteSpace(menu.Name) ? "Unnamed Menu" : menu.Name;
            menu.Items ??= [];

            foreach (var item in menu.Items)
            {
                item.Id = string.IsNullOrWhiteSpace(item.Id) ? Guid.NewGuid().ToString("N") : item.Id;
                item.Title = string.IsNullOrWhiteSpace(item.Title) ? "Unnamed Item" : item.Title;
                item.ColorHex = string.IsNullOrWhiteSpace(item.ColorHex) ? "#4F8EF7" : item.ColorHex;
            }
        }

        foreach (var scenario in _configuration.Scenarios)
        {
            scenario.Id = string.IsNullOrWhiteSpace(scenario.Id) ? Guid.NewGuid().ToString("N") : scenario.Id;
            scenario.Name = string.IsNullOrWhiteSpace(scenario.Name) ? "Unnamed Scenario" : scenario.Name;
            scenario.Steps ??= [];
        }

        if (!_configuration.Menus.Any())
        {
            var fallback = ConfigService.CreateDefaultConfiguration();
            _configuration = fallback;

            if (_mainForm is not null && !_mainForm.IsDisposed)
            {
                _mainForm.AttachConfiguration(_configuration);
            }

            return;
        }

        if (_configuration.Menus.All(menu => menu.Id != _configuration.DefaultMenuId))
        {
            _configuration.DefaultMenuId = _configuration.Menus[0].Id;
        }
    }

    private ScenarioDefinition? ResolveScenarioById(string scenarioId)
    {
        return _configuration.Scenarios.FirstOrDefault(scenario => scenario.Id == scenarioId);
    }

    private void ExitApplication()
    {
        ExitThread();
    }

    protected override void ExitThreadCore()
    {
        _isExiting = true;
        SaveConfiguration();

        if (_radialMenuForm is not null && !_radialMenuForm.IsDisposed)
        {
            _radialMenuForm.Close();
            _radialMenuForm.Dispose();
            _radialMenuForm = null;
        }

        if (_mainForm is not null && !_mainForm.IsDisposed)
        {
            _mainForm.FormClosing -= MainForm_FormClosing;
            _mainForm.Close();
            _mainForm.Dispose();
        }

        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _hotkeyManager.Dispose();
        base.ExitThreadCore();
    }
}
