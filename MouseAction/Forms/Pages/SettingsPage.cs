using MouseAction.Forms.Controls;
using MouseAction.Models;

namespace MouseAction.Forms.Pages;

public sealed class SettingsPage : EditorPageBase
{
    private readonly Label _hotkeyValueLabel = new();
    private readonly Label _configPathValueLabel = new();

    public override string PageTitle => "Settings";

    public override string PageSubtitle => "A calmer home for global shortcuts, tray behavior, and local app preferences.";

    public event EventHandler? CaptureHotkeyRequested;

    public SettingsPage()
    {
        BackColor = UiTheme.AppBackground;
        Dock = DockStyle.Fill;

        _hotkeyValueLabel.AutoSize = true;
        _hotkeyValueLabel.Dock = DockStyle.Top;
        _hotkeyValueLabel.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
        _hotkeyValueLabel.ForeColor = UiTheme.TextPrimary;

        _configPathValueLabel.AutoSize = true;
        _configPathValueLabel.Dock = DockStyle.Top;
        _configPathValueLabel.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
        _configPathValueLabel.ForeColor = UiTheme.TextSecondary;
        _configPathValueLabel.MaximumSize = new Size(0, 0);

        Controls.Add(BuildLayout());
    }

    public override void BindData(AppConfiguration configuration, string configPath)
    {
        _hotkeyValueLabel.Text = configuration.GlobalHotkey?.ToString() ?? "Not set";
        _configPathValueLabel.Text = configPath;
    }

    private Control BuildLayout()
    {
        var root = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(24)
        };

        var stack = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false
        };

        stack.Controls.Add(BuildHotkeyCard());
        stack.Controls.Add(BuildTrayCard());
        stack.Controls.Add(BuildStorageCard());

        root.Controls.Add(stack);
        return root;
    }

    private Control BuildHotkeyCard()
    {
        var card = new CardPanel
        {
            Width = 940,
            Height = 180,
            Margin = new Padding(0, 0, 0, 18)
        };

        var captureButton = new Button
        {
            Text = "Change Hotkey",
            AutoSize = true,
            FlatStyle = FlatStyle.Flat,
            UseVisualStyleBackColor = false,
            BackColor = UiTheme.Accent,
            ForeColor = Color.White,
            Padding = new Padding(14, 8, 14, 8)
        };
        captureButton.FlatAppearance.BorderSize = 0;
        captureButton.Click += (_, _) => CaptureHotkeyRequested?.Invoke(this, EventArgs.Empty);

        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 44,
            FlowDirection = FlowDirection.LeftToRight
        };
        buttonPanel.Controls.Add(captureButton);

        var helperLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 40,
            Font = new Font("Segoe UI", 9f, FontStyle.Regular),
            ForeColor = UiTheme.TextSecondary,
            Text = "This still uses the existing global hotkey registration flow. Save your changes to apply them in the running tray app."
        };

        card.Controls.Add(buttonPanel);
        card.Controls.Add(helperLabel);
        card.Controls.Add(_hotkeyValueLabel);
        card.Controls.Add(new SectionHeader
        {
            Title = "Global Hotkey",
            Subtitle = "Open the radial wheel anywhere with a shortcut that feels natural."
        });
        return card;
    }

    private Control BuildTrayCard()
    {
        var card = new CardPanel
        {
            Width = 940,
            Height = 190,
            Margin = new Padding(0, 0, 0, 18)
        };

        var optionPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(0, 10, 0, 0)
        };

        optionPanel.Controls.Add(CreateInfoRow("Tray behavior", "MouseAction already keeps running in the system tray so the hotkey stays available in the background."));
        optionPanel.Controls.Add(CreateInfoRow("Startup", "Launch with Windows is not wired yet, so it is intentionally not shown as a fake toggle."));
        optionPanel.Controls.Add(CreateInfoRow("Startup tip", "The tray app is ready as soon as the icon appears. This card documents the current behavior instead of exposing disabled controls."));

        card.Controls.Add(optionPanel);
        card.Controls.Add(new SectionHeader
        {
            Title = "Tray & Startup",
            Subtitle = "Current tray behavior is documented here so the page stays honest until more settings are fully wired."
        });
        return card;
    }

    private Control BuildStorageCard()
    {
        var card = new CardPanel
        {
            Width = 940,
            Height = 170,
            Margin = new Padding(0)
        };

        var helperLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 52,
            Font = new Font("Segoe UI", 9f, FontStyle.Regular),
            ForeColor = UiTheme.TextSecondary,
            Text = "Your menus and scenarios still use the same JSON storage as before, so phase 2 can safely build on top of this layout."
        };

        card.Controls.Add(helperLabel);
        card.Controls.Add(_configPathValueLabel);
        card.Controls.Add(new SectionHeader
        {
            Title = "App Storage",
            Subtitle = "Local files stay compatible with the current config service."
        });
        return card;
    }

    private static Control CreateInfoRow(string title, string body)
    {
        var card = new CardPanel
        {
            Width = 860,
            AutoSize = true,
            Padding = new Padding(14),
            BackColor = UiTheme.SurfaceMuted,
            Margin = new Padding(0, 0, 0, 10)
        };

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false
        };
        flow.Controls.Add(new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = UiTheme.TextPrimary,
            Text = title
        });
        flow.Controls.Add(new Label
        {
            AutoSize = true,
            MaximumSize = new Size(800, 0),
            Margin = new Padding(0, 6, 0, 0),
            Font = new Font("Segoe UI", 8.9f, FontStyle.Regular),
            ForeColor = UiTheme.TextSecondary,
            Text = body
        });
        card.Controls.Add(flow);
        return card;
    }
}
