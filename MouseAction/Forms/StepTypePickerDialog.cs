using MouseAction.Forms.Controls;
using MouseAction.Models;

namespace MouseAction.Forms;

public sealed class StepTypePickerDialog : Form
{
    private readonly FlowLayoutPanel _contentFlow = new();

    public StepTypePickerDialog()
    {
        Text = "Add Step";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        ShowInTaskbar = false;
        MinimizeBox = false;
        MaximizeBox = false;
        ClientSize = new Size(760, 560);
        BackColor = UiTheme.AppBackground;

        _contentFlow.Dock = DockStyle.Fill;
        _contentFlow.FlowDirection = FlowDirection.TopDown;
        _contentFlow.WrapContents = false;
        _contentFlow.AutoScroll = true;
        _contentFlow.Padding = new Padding(24);

        Controls.Add(_contentFlow);

        BuildContent();
    }

    public ScenarioStepType? SelectedStepType { get; private set; }

    private void BuildContent()
    {
        _contentFlow.Controls.Add(CreateHeaderCard());
        _contentFlow.Controls.Add(CreateGroup("Keyboard", [
            CreateOption(ScenarioStepType.SendKeys, "Press shortcut", "Send a shortcut like Ctrl+S or Ctrl+Shift+V."),
            CreateOption(ScenarioStepType.InsertText, "Type text", "Insert predefined text or a multiline message.")
        ]));
        _contentFlow.Controls.Add(CreateGroup("App / Process", [
            CreateOption(ScenarioStepType.LaunchProcess, "Open app", "Launch an application or executable with optional arguments."),
            CreateOption(ScenarioStepType.RunCommand, "Run command", "Run a command or script step as part of the scenario.")
        ]));
        _contentFlow.Controls.Add(CreateGroup("Browser", [
            CreateOption(ScenarioStepType.OpenUrl, "Open website", "Open a specific URL in the default browser.")
        ]));
        _contentFlow.Controls.Add(CreateGroup("Clipboard", [
            CreateOption(ScenarioStepType.CopyToClipboard, "Copy to clipboard", "Place text on the clipboard for later paste."),
            CreateOption(ScenarioStepType.PasteClipboard, "Paste clipboard", "Paste current clipboard contents into the focused app.")
        ]));
        _contentFlow.Controls.Add(CreateGroup("Timing", [
            CreateOption(ScenarioStepType.Delay, "Wait", "Pause the scenario for a number of milliseconds.")
        ]));
        _contentFlow.Controls.Add(CreateGroup("Window", [
            CreateOption(ScenarioStepType.ActivateWindow, "Focus window", "Bring an existing app window to the front by title.")
        ]));
        _contentFlow.Controls.Add(CreateGroup("Mouse", [
            CreateOption(ScenarioStepType.MouseClick, "Mouse click", "Send a left, right, or middle click.")
        ]));
    }

    private Control CreateHeaderCard()
    {
        var card = new CardPanel
        {
            Width = 680,
            Height = 88,
            Margin = new Padding(0, 0, 0, 16)
        };

        card.Controls.Add(new Label
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = new Font("Segoe UI", 10f, FontStyle.Regular),
            ForeColor = UiTheme.TextSecondary,
            Padding = new Padding(0, 6, 0, 0),
            Text = "Pick the next building block for this scenario. The editor on the right will only show the fields that matter for that step."
        });
        card.Controls.Add(new Label
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            Font = new Font("Segoe UI", 14f, FontStyle.Bold),
            ForeColor = UiTheme.TextPrimary,
            Text = "Choose a step type"
        });

        return card;
    }

    private Control CreateGroup(string title, Control[] options)
    {
        var card = new CardPanel
        {
            Width = 680,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 16),
            Padding = new Padding(18)
        };

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            WrapContents = true,
            FlowDirection = FlowDirection.LeftToRight
        };

        flow.Controls.AddRange(options);

        card.Controls.Add(flow);
        card.Controls.Add(new SectionHeader
        {
            Title = title,
            Subtitle = $"Choose from the {title.ToLowerInvariant()} building blocks."
        });

        return card;
    }

    private Control CreateOption(ScenarioStepType stepType, string title, string description)
    {
        var button = new Button
        {
            Width = 200,
            Height = 86,
            Margin = new Padding(0, 0, 12, 12),
            FlatStyle = FlatStyle.Flat,
            UseVisualStyleBackColor = false,
            BackColor = UiTheme.SurfaceMuted,
            ForeColor = UiTheme.TextPrimary,
            TextAlign = ContentAlignment.TopLeft,
            Text = title
        };

        button.Click += (_, _) =>
        {
            SelectedStepType = stepType;
            DialogResult = DialogResult.OK;
            Close();
        };

        var descriptionLabel = new Label
        {
            Dock = DockStyle.Fill,
            Text = description,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
            ForeColor = UiTheme.TextSecondary,
            Padding = new Padding(12, 30, 12, 12),
            BackColor = Color.Transparent
        };
        descriptionLabel.Click += (_, _) =>
        {
            SelectedStepType = stepType;
            DialogResult = DialogResult.OK;
            Close();
        };

        button.Controls.Add(descriptionLabel);
        return button;
    }
}
