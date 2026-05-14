using MouseAction.Forms.Controls;
using MouseAction.Forms.Pages;
using MouseAction.Models;

namespace MouseAction.Forms;

public sealed class MainForm : Form
{
    private readonly Action _saveConfiguration;
    private readonly Action _previewWheel;
    private readonly string _configPath;
    private readonly Dictionary<EditorPageKind, SidebarNavButton> _navButtons = [];
    private readonly Dictionary<EditorPageKind, EditorPageBase> _pages = [];
    private readonly Panel _pageHost = new() { Dock = DockStyle.Fill, BackColor = UiTheme.AppBackground };
    private readonly Label _headerTitleLabel = new();
    private readonly Label _headerSubtitleLabel = new();
    private readonly ToolStripStatusLabel _statusLabel = new() { Text = "Ready" };
    private readonly TemplatesPage _templatesPage = new();
    private readonly MenusPage _menusPage = new();
    private readonly ScenariosPage _scenariosPage = new();
    private readonly SettingsPage _settingsPage = new();
    private AppConfiguration _configuration;
    private EditorPageKind _selectedPage = EditorPageKind.Scenarios;

    public MainForm(AppConfiguration configuration, string configPath, Action saveConfiguration, Action previewWheel)
    {
        _configuration = configuration;
        _configPath = configPath;
        _saveConfiguration = saveConfiguration;
        _previewWheel = previewWheel;

        Text = "MouseAction Editor";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1480, 920);
        MinimumSize = new Size(1180, 760);
        Icon = SystemIcons.Application;
        BackColor = UiTheme.AppBackground;

        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);

        _settingsPage.CaptureHotkeyRequested += (_, _) => CaptureHotkey();
        _templatesPage.TemplateScenarioRequested += (_, args) => HandleTemplateScenarioRequested(args);
        _menusPage.NewScenarioRequested += (_, _) => HandleMenuScenarioRequested();

        InitializeLayout();
        InitializePages();
        SelectPage(EditorPageKind.Scenarios);
        RefreshFromConfiguration();
    }

    public void AttachConfiguration(AppConfiguration configuration)
    {
        _configuration = configuration;
        RefreshFromConfiguration();
    }

    public void RefreshFromConfiguration()
    {
        foreach (var page in _pages.Values)
        {
            page.BindData(_configuration, _configPath);
        }

        UpdateHeader();
    }

    public void OpenSettingsTab()
    {
        SelectPage(EditorPageKind.Settings);
    }

    private void InitializeLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.AppBackground,
            ColumnCount = 2,
            RowCount = 1
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 236f));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        root.Controls.Add(BuildSidebar(), 0, 0);
        root.Controls.Add(BuildContentShell(), 1, 0);

        var statusStrip = new StatusStrip
        {
            BackColor = UiTheme.Surface,
            SizingGrip = false
        };
        statusStrip.Items.Add(_statusLabel);

        Controls.Add(root);
        Controls.Add(statusStrip);
    }

    private Control BuildSidebar()
    {
        var sidebar = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.SidebarBackground,
            Padding = new Padding(18, 20, 18, 18)
        };

        var brandPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 98
        };

        var titleLabel = new Label
        {
            AutoSize = true,
            Dock = DockStyle.Top,
            Font = new Font("Segoe UI", 18f, FontStyle.Bold),
            ForeColor = Color.White,
            Text = "MouseAction"
        };

        var subtitleLabel = new Label
        {
            AutoSize = true,
            Dock = DockStyle.Top,
            Font = new Font("Segoe UI", 9f, FontStyle.Regular),
            ForeColor = UiTheme.SidebarMutedForeground,
            Padding = new Padding(0, 8, 0, 0),
            Text = "Radial menus and scenario building for Windows."
        };

        brandPanel.Controls.Add(subtitleLabel);
        brandPanel.Controls.Add(titleLabel);

        var navPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(0, 16, 0, 0)
        };

        navPanel.Controls.Add(CreateNavButton(EditorPageKind.Templates, "Templates"));
        navPanel.Controls.Add(CreateNavButton(EditorPageKind.Scenarios, "My Scenarios"));
        navPanel.Controls.Add(CreateNavButton(EditorPageKind.Menus, "Menus"));
        navPanel.Controls.Add(CreateNavButton(EditorPageKind.Settings, "Settings"));

        var footerLabel = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 80,
            Font = new Font("Segoe UI", 8.8f, FontStyle.Regular),
            ForeColor = UiTheme.SidebarMutedForeground,
            Text = "Templates are optional starters. My Scenarios is your main library, and Menus are where those scenarios and actions get used."
        };

        sidebar.Controls.Add(footerLabel);
        sidebar.Controls.Add(navPanel);
        sidebar.Controls.Add(brandPanel);
        return sidebar;
    }

    private Control BuildContentShell()
    {
        var shell = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.AppBackground,
            ColumnCount = 1,
            RowCount = 2
        };
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 118f));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        shell.Controls.Add(BuildHeaderCard(), 0, 0);
        shell.Controls.Add(_pageHost, 0, 1);

        return shell;
    }

    private Control BuildHeaderCard()
    {
        var card = new CardPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(24, 24, 24, 12),
            Padding = new Padding(22, 18, 22, 18)
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        _headerTitleLabel.AutoSize = true;
        _headerTitleLabel.Dock = DockStyle.Top;
        _headerTitleLabel.Font = new Font("Segoe UI", 19f, FontStyle.Bold);
        _headerTitleLabel.ForeColor = UiTheme.TextPrimary;

        _headerSubtitleLabel.AutoSize = true;
        _headerSubtitleLabel.Dock = DockStyle.Top;
        _headerSubtitleLabel.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        _headerSubtitleLabel.ForeColor = UiTheme.TextSecondary;
        _headerSubtitleLabel.Padding = new Padding(0, 8, 0, 0);

        var textPanel = new Panel { Dock = DockStyle.Fill };
        textPanel.Controls.Add(_headerSubtitleLabel);
        textPanel.Controls.Add(_headerTitleLabel);

        var actionPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0, 10, 0, 0)
        };

        var previewButton = CreateActionButton("Open Wheel", UiTheme.SurfaceMuted, UiTheme.TextPrimary);
        previewButton.Click += (_, _) => _previewWheel();

        var saveButton = CreateActionButton("Save Changes", UiTheme.Accent, Color.White);
        saveButton.Click += (_, _) =>
        {
            _saveConfiguration();
            MarkSaved();
            RefreshFromConfiguration();
        };

        actionPanel.Controls.Add(previewButton);
        actionPanel.Controls.Add(saveButton);

        layout.Controls.Add(textPanel, 0, 0);
        layout.Controls.Add(actionPanel, 1, 0);

        card.Controls.Add(layout);
        return card;
    }

    private void InitializePages()
    {
        RegisterPage(EditorPageKind.Templates, _templatesPage);
        RegisterPage(EditorPageKind.Menus, _menusPage);
        RegisterPage(EditorPageKind.Scenarios, _scenariosPage);
        RegisterPage(EditorPageKind.Settings, _settingsPage);
    }

    private void RegisterPage(EditorPageKind pageKind, EditorPageBase page)
    {
        page.Dock = DockStyle.Fill;
        page.Visible = false;
        page.ContentChanged += (_, message) => MarkDirty(message);
        _pages[pageKind] = page;
        _pageHost.Controls.Add(page);
    }

    private SidebarNavButton CreateNavButton(EditorPageKind pageKind, string text)
    {
        var button = new SidebarNavButton
        {
            Text = text,
            Margin = new Padding(0, 0, 0, 8)
        };

        button.Click += (_, _) => SelectPage(pageKind);
        _navButtons[pageKind] = button;
        return button;
    }

    private static Button CreateActionButton(string text, Color background, Color foreground)
    {
        return new Button
        {
            Text = text,
            AutoSize = true,
            FlatStyle = FlatStyle.Flat,
            UseVisualStyleBackColor = false,
            BackColor = background,
            ForeColor = foreground,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Padding = new Padding(16, 10, 16, 10),
            Margin = new Padding(0, 0, 10, 0)
        };
    }

    private void SelectPage(EditorPageKind pageKind)
    {
        _selectedPage = pageKind;

        foreach (var pair in _pages)
        {
            pair.Value.Visible = pair.Key == pageKind;

            if (pair.Key == pageKind)
            {
                pair.Value.BringToFront();
            }
        }

        foreach (var pair in _navButtons)
        {
            pair.Value.Selected = pair.Key == pageKind;
        }

        UpdateHeader();
    }

    private void UpdateHeader()
    {
        if (!_pages.TryGetValue(_selectedPage, out var page))
        {
            return;
        }

        _headerTitleLabel.Text = page.PageTitle;
        _headerSubtitleLabel.Text = page.PageSubtitle;
    }

    private void CaptureHotkey()
    {
        using var dialog = new HotkeyEditorForm(_configuration.GlobalHotkey ?? HotkeyDefinition.Default());

        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.SelectedHotkey is null)
        {
            return;
        }

        _configuration.GlobalHotkey = dialog.SelectedHotkey;
        _settingsPage.BindData(_configuration, _configPath);
        MarkDirty("Hotkey updated. Save changes to apply it.");
    }

    private void HandleTemplateScenarioRequested(TemplateScenarioRequestedEventArgs args)
    {
        var scenarioId = _scenariosPage.ImportScenario(args.Scenario, args.TemplateName, notifyChange: false);
        RefreshFromConfiguration();
        _scenariosPage.FocusScenario(scenarioId);
        SelectPage(EditorPageKind.Scenarios);
        MarkDirty($"Template '{args.TemplateName}' created a new editable scenario.");
    }

    private void HandleMenuScenarioRequested()
    {
        var scenarioId = _scenariosPage.CreateScenarioFromScratch(
            name: "New Scenario",
            description: "Describe what this scenario should help this menu segment do.",
            notifyChange: false);

        _menusPage.AssignScenarioToSelectedSegment(scenarioId);
        RefreshFromConfiguration();
        _scenariosPage.FocusScenario(scenarioId);
        SelectPage(EditorPageKind.Scenarios);
        MarkDirty("New scenario created and linked to the selected menu segment.");
    }

    private void MarkDirty(string message = "Unsaved changes")
    {
        _statusLabel.Text = message;
    }

    private void MarkSaved()
    {
        _statusLabel.Text = $"Saved at {DateTime.Now:HH:mm:ss}";
    }

    private enum EditorPageKind
    {
        Templates,
        Menus,
        Scenarios,
        Settings
    }
}
