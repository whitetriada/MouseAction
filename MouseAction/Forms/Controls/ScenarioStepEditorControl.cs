using System.ComponentModel;
using MouseAction.Models;

namespace MouseAction.Forms.Controls;

public sealed class ScenarioStepEditorControl : UserControl
{
    private readonly CardPanel _card = new() { Dock = DockStyle.Fill, Padding = new Padding(18) };
    private readonly Label _stepNameLabel = new();
    private readonly Label _stepSummaryLabel = new();
    private readonly Label _validationLabel = new();
    private readonly CheckBox _enabledCheckBox = new();
    private readonly Panel _editorHost = new() { Dock = DockStyle.Fill, BackColor = Color.Transparent };
    private ScenarioStep? _step;
    private bool _bindingStepState;

    public event EventHandler<string>? StepChanged;

    public ScenarioStepEditorControl()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.Transparent;

        _stepNameLabel.Dock = DockStyle.Top;
        _stepNameLabel.AutoSize = true;
        _stepNameLabel.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
        _stepNameLabel.ForeColor = UiTheme.TextPrimary;

        _stepSummaryLabel.Dock = DockStyle.Top;
        _stepSummaryLabel.AutoSize = true;
        _stepSummaryLabel.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
        _stepSummaryLabel.ForeColor = UiTheme.TextSecondary;
        _stepSummaryLabel.Padding = new Padding(0, 6, 0, 0);

        _validationLabel.Dock = DockStyle.Top;
        _validationLabel.AutoSize = true;
        _validationLabel.Font = new Font("Segoe UI", 8.75f, FontStyle.Regular);
        _validationLabel.ForeColor = Color.Firebrick;
        _validationLabel.Padding = new Padding(0, 10, 0, 8);

        _enabledCheckBox.Text = "Include this step";
        _enabledCheckBox.AutoSize = true;
        _enabledCheckBox.Dock = DockStyle.Top;
        _enabledCheckBox.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
        _enabledCheckBox.CheckedChanged += (_, _) =>
        {
            if (_bindingStepState || _step is null)
            {
                return;
            }

            _step.IsEnabled = _enabledCheckBox.Checked;
            RefreshHeader();
            EmitChanged("Step updated.");
        };

        _card.Controls.Add(_editorHost);
        _card.Controls.Add(_validationLabel);
        _card.Controls.Add(_enabledCheckBox);
        _card.Controls.Add(_stepSummaryLabel);
        _card.Controls.Add(_stepNameLabel);
        _card.Controls.Add(new SectionHeader
        {
            Title = "Selected Step",
            Subtitle = "Only the fields relevant to this step type are shown."
        });

        Controls.Add(_card);
        BindStep(null);
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ScenarioStep? Step => _step;

    public void BindStep(ScenarioStep? step)
    {
        _step = step;
        RebuildEditor();
    }

    private void RebuildEditor()
    {
        _editorHost.Controls.Clear();
        RefreshHeader();

        if (_step is null)
        {
            _editorHost.Controls.Add(CreateInfoLabel("Pick a step in the builder to edit it here."));
            return;
        }

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(0)
        };

        switch (_step.StepType)
        {
            case ScenarioStepType.Delay:
                flow.Controls.Add(CreateWaitEditor());
                break;
            case ScenarioStepType.SendKeys:
                flow.Controls.Add(CreateShortcutEditor());
                break;
            case ScenarioStepType.InsertText:
                flow.Controls.Add(CreateTextEditor("Text to type", value =>
                {
                    _step.PrimaryValue = value;
                    EmitChanged("Text step updated.");
                }, _step.PrimaryValue, "Example: Hello world"));
                break;
            case ScenarioStepType.LaunchProcess:
                flow.Controls.Add(CreateOpenAppEditor());
                break;
            case ScenarioStepType.OpenUrl:
                flow.Controls.Add(CreateSingleLineEditor("Website URL", _step.PrimaryValue, value =>
                {
                    _step.PrimaryValue = value;
                    EmitChanged("Website step updated.");
                }, "Example: https://example.com"));
                break;
            case ScenarioStepType.RunCommand:
                flow.Controls.Add(CreateRunCommandEditor());
                break;
            case ScenarioStepType.CopyToClipboard:
                flow.Controls.Add(CreateTextEditor("Clipboard text", value =>
                {
                    _step.PrimaryValue = value;
                    EmitChanged("Clipboard step updated.");
                }, _step.PrimaryValue, "The text that should be copied before later steps run."));
                break;
            case ScenarioStepType.PasteClipboard:
                flow.Controls.Add(CreateInfoCard("No extra input is needed. This step pastes the current clipboard into the focused application."));
                break;
            case ScenarioStepType.ActivateWindow:
                flow.Controls.Add(CreateSingleLineEditor("Window title contains", _step.PrimaryValue, value =>
                {
                    _step.PrimaryValue = value;
                    EmitChanged("Window focus step updated.");
                }, "Example: Chrome"));
                break;
            case ScenarioStepType.MouseClick:
                flow.Controls.Add(CreateMouseClickEditor());
                break;
        }

        _editorHost.Controls.Add(flow);
    }

    private void RefreshHeader()
    {
        _bindingStepState = true;

        if (_step is null)
        {
            _stepNameLabel.Text = "No step selected";
            _stepSummaryLabel.Text = "Choose a step card from the scenario builder.";
            _enabledCheckBox.Visible = false;
            _enabledCheckBox.Checked = false;
            _validationLabel.Text = string.Empty;
            _bindingStepState = false;
            return;
        }

        _enabledCheckBox.Visible = true;
        _enabledCheckBox.Checked = _step.IsEnabled;
        _stepNameLabel.Text = EditorDisplayFormatter.GetStepFriendlyName(_step.StepType);
        _stepSummaryLabel.Text = EditorDisplayFormatter.BuildStepSummary(_step);
        _validationLabel.Text = BuildValidationMessage(_step);
        _bindingStepState = false;
    }

    private Control CreateWaitEditor()
    {
        var input = new NumericUpDown
        {
            Minimum = 0,
            Maximum = 600000,
            Increment = 50,
            Width = 160,
            Value = _step?.DelayMilliseconds ?? 250
        };
        input.ValueChanged += (_, _) =>
        {
            if (_step is null)
            {
                return;
            }

            _step.DelayMilliseconds = (int)input.Value;
            EmitChanged("Wait step updated.");
        };

        return CreateFieldCard("Duration", "Set how long the scenario should pause before continuing.", input);
    }

    private Control CreateShortcutEditor()
    {
        return CreateSingleLineEditor("Shortcut", _step?.PrimaryValue ?? string.Empty, value =>
        {
            if (_step is null)
            {
                return;
            }

            _step.PrimaryValue = value;
            EmitChanged("Shortcut step updated.");
        }, "Example: ^s for Ctrl+S or ^+v for Ctrl+Shift+V");
    }

    private Control CreateOpenAppEditor()
    {
        var container = CreateFieldStackCard("Open app", "Launch an application with optional arguments and working directory.");
        var flow = (FlowLayoutPanel)container.Controls[0];

        var pathBox = CreateTextBox(_step?.PrimaryValue ?? string.Empty);
        var browseButton = CreateInlineButton("Browse");
        browseButton.Click += (_, _) =>
        {
            using var dialog = new OpenFileDialog();
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK || _step is null)
            {
                return;
            }

            _step.PrimaryValue = dialog.FileName;
            pathBox.Text = dialog.FileName;
            EmitChanged("App step updated.");
        };

        flow.Controls.Add(CreateFieldPanel("Application path", pathBox, browseButton));

        var argsBox = CreateTextBox(_step?.SecondaryValue ?? string.Empty);
        argsBox.TextChanged += (_, _) =>
        {
            if (_step is null)
            {
                return;
            }

            _step.SecondaryValue = argsBox.Text;
            EmitChanged("App step updated.");
        };
        flow.Controls.Add(CreateFieldPanel("Arguments", argsBox));

        var workingDirBox = CreateTextBox(_step?.WorkingDirectory ?? string.Empty);
        var folderButton = CreateInlineButton("Browse");
        folderButton.Click += (_, _) =>
        {
            using var dialog = new FolderBrowserDialog();
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK || _step is null)
            {
                return;
            }

            _step.WorkingDirectory = dialog.SelectedPath;
            workingDirBox.Text = dialog.SelectedPath;
            EmitChanged("App step updated.");
        };
        workingDirBox.TextChanged += (_, _) =>
        {
            if (_step is null)
            {
                return;
            }

            _step.WorkingDirectory = workingDirBox.Text;
            EmitChanged("App step updated.");
        };
        flow.Controls.Add(CreateFieldPanel("Working directory", workingDirBox, folderButton));

        return container;
    }

    private Control CreateRunCommandEditor()
    {
        var container = CreateFieldStackCard("Run command", "Use a command line or script. Existing configs remain compatible.");
        var flow = (FlowLayoutPanel)container.Controls[0];

        var commandBox = CreateTextBox(_step?.PrimaryValue ?? string.Empty);
        commandBox.TextChanged += (_, _) =>
        {
            if (_step is null)
            {
                return;
            }

            _step.PrimaryValue = commandBox.Text;
            EmitChanged("Command step updated.");
        };
        flow.Controls.Add(CreateFieldPanel("Command", commandBox));

        var argsBox = CreateTextBox(_step?.SecondaryValue ?? string.Empty);
        argsBox.TextChanged += (_, _) =>
        {
            if (_step is null)
            {
                return;
            }

            _step.SecondaryValue = argsBox.Text;
            EmitChanged("Command step updated.");
        };
        flow.Controls.Add(CreateFieldPanel("Arguments", argsBox));

        var workingDirBox = CreateTextBox(_step?.WorkingDirectory ?? string.Empty);
        workingDirBox.TextChanged += (_, _) =>
        {
            if (_step is null)
            {
                return;
            }

            _step.WorkingDirectory = workingDirBox.Text;
            EmitChanged("Command step updated.");
        };
        flow.Controls.Add(CreateFieldPanel("Working directory", workingDirBox));
        flow.Controls.Add(CreateHelperLabel("Tip: leave Arguments empty if you already write a full shell command in the Command field."));

        return container;
    }

    private Control CreateMouseClickEditor()
    {
        var container = CreateFieldStackCard("Mouse click", "Pick the mouse button and optional coordinates for the click step.");
        var flow = (FlowLayoutPanel)container.Controls[0];

        var buttonCombo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 160
        };
        buttonCombo.Items.AddRange(["Left", "Right", "Middle"]);
        buttonCombo.SelectedItem = EditorDisplayFormatter.NormalizeMouseButton(_step?.PrimaryValue);
        buttonCombo.SelectedIndexChanged += (_, _) =>
        {
            if (_step is null || buttonCombo.SelectedItem is null)
            {
                return;
            }

            _step.PrimaryValue = buttonCombo.SelectedItem.ToString()!.ToLowerInvariant();
            EmitChanged("Mouse step updated.");
        };

        flow.Controls.Add(CreateFieldPanel("Button", buttonCombo));

        var coordinatesPanel = new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };
        var xInput = new NumericUpDown
        {
            Minimum = -1,
            Maximum = 10000,
            Width = 94,
            Value = _step?.MouseX ?? -1
        };
        var yInput = new NumericUpDown
        {
            Minimum = -1,
            Maximum = 10000,
            Width = 94,
            Value = _step?.MouseY ?? -1
        };
        xInput.ValueChanged += (_, _) =>
        {
            if (_step is null)
            {
                return;
            }

            _step.MouseX = (int)xInput.Value;
            EmitChanged("Mouse step updated.");
        };
        yInput.ValueChanged += (_, _) =>
        {
            if (_step is null)
            {
                return;
            }

            _step.MouseY = (int)yInput.Value;
            EmitChanged("Mouse step updated.");
        };
        coordinatesPanel.Controls.Add(CreateInlineValuePanel("X", xInput));
        coordinatesPanel.Controls.Add(CreateInlineValuePanel("Y", yInput));
        flow.Controls.Add(CreateFieldPanel("Coordinates", coordinatesPanel));
        flow.Controls.Add(CreateHelperLabel("Use -1 to keep the click at the current cursor position."));
        return container;
    }

    private Control CreateTextEditor(string label, Action<string> onChanged, string initialValue, string helperText)
    {
        var textBox = new TextBox
        {
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            Width = 240,
            Height = 110,
            Text = initialValue
        };

        textBox.TextChanged += (_, _) => onChanged(textBox.Text);

        var container = CreateFieldStackCard(label, helperText);
        var flow = (FlowLayoutPanel)container.Controls[0];
        flow.Controls.Add(textBox);
        return container;
    }

    private Control CreateSingleLineEditor(string label, string initialValue, Action<string> onChanged, string helperText)
    {
        var textBox = CreateTextBox(initialValue);
        textBox.TextChanged += (_, _) => onChanged(textBox.Text);
        return CreateFieldCard(label, helperText, textBox);
    }

    private Control CreateFieldCard(string title, string description, Control input)
    {
        var card = new CardPanel
        {
            AutoSize = true,
            Width = 260,
            Margin = new Padding(0, 0, 0, 12),
            Padding = new Padding(16)
        };

        var layout = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false
        };

        layout.Controls.Add(new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = UiTheme.TextPrimary,
            Text = title
        });
        layout.Controls.Add(new Label
        {
            AutoSize = true,
            MaximumSize = new Size(220, 0),
            Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
            ForeColor = UiTheme.TextSecondary,
            Margin = new Padding(0, 4, 0, 10),
            Text = description
        });
        layout.Controls.Add(input);

        card.Controls.Add(layout);
        return card;
    }

    private Control CreateFieldStackCard(string title, string description)
    {
        var card = new CardPanel
        {
            AutoSize = true,
            Width = 260,
            Margin = new Padding(0, 0, 0, 12),
            Padding = new Padding(16)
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
            MaximumSize = new Size(220, 0),
            Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
            ForeColor = UiTheme.TextSecondary,
            Margin = new Padding(0, 4, 0, 10),
            Text = description
        });

        card.Controls.Add(flow);
        return card;
    }

    private static Control CreateFieldPanel(string label, Control input, Control? trailing = null)
    {
        var panel = new TableLayoutPanel
        {
            AutoSize = true,
            ColumnCount = trailing is null ? 1 : 2,
            Margin = new Padding(0, 0, 0, 10)
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        if (trailing is not null)
        {
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        }

        panel.Controls.Add(new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
            ForeColor = UiTheme.TextPrimary,
            Text = label,
            Margin = new Padding(0, 0, 0, 4)
        }, 0, 0);
        panel.SetColumnSpan(panel.Controls[0], trailing is null ? 1 : 2);
        panel.Controls.Add(input, 0, 1);
        if (trailing is not null)
        {
            trailing.Margin = new Padding(8, 0, 0, 0);
            panel.Controls.Add(trailing, 1, 1);
        }

        return panel;
    }

    private static Label CreateHelperLabel(string text)
    {
        return new Label
        {
            AutoSize = true,
            MaximumSize = new Size(220, 0),
            Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
            ForeColor = UiTheme.TextSecondary,
            Margin = new Padding(0, 2, 0, 0),
            Text = text
        };
    }

    private static Control CreateInfoCard(string text)
    {
        var card = new CardPanel
        {
            AutoSize = true,
            Width = 260,
            Padding = new Padding(14),
            BackColor = UiTheme.SurfaceMuted,
            Margin = new Padding(0, 4, 0, 0)
        };

        card.Controls.Add(new Label
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            MaximumSize = new Size(220, 0),
            Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
            ForeColor = UiTheme.TextSecondary,
            Text = text
        });

        return card;
    }

    private static Label CreateInfoLabel(string text)
    {
        return new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular),
            ForeColor = UiTheme.TextSecondary,
            Text = text
        };
    }

    private static TextBox CreateTextBox(string value)
    {
        return new TextBox
        {
            Width = 220,
            Text = value
        };
    }

    private static Button CreateInlineButton(string text)
    {
        return new Button
        {
            Text = text,
            AutoSize = true,
            FlatStyle = FlatStyle.Flat,
            UseVisualStyleBackColor = false,
            BackColor = UiTheme.SurfaceMuted,
            ForeColor = UiTheme.TextPrimary,
            Padding = new Padding(10, 6, 10, 6)
        };
    }

    private static Control CreateInlineValuePanel(string label, Control input)
    {
        var panel = new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0, 0, 10, 0)
        };
        panel.Controls.Add(new Label
        {
            AutoSize = true,
            Margin = new Padding(0, 7, 6, 0),
            Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
            ForeColor = UiTheme.TextPrimary,
            Text = label
        });
        panel.Controls.Add(input);
        return panel;
    }

    private string BuildValidationMessage(ScenarioStep step)
    {
        return step.StepType switch
        {
            ScenarioStepType.Delay when step.DelayMilliseconds <= 0 => "Wait duration is currently 0 ms.",
            ScenarioStepType.SendKeys when string.IsNullOrWhiteSpace(step.PrimaryValue) => "Add a shortcut to make this step useful.",
            ScenarioStepType.InsertText when string.IsNullOrWhiteSpace(step.PrimaryValue) => "Text step is empty right now.",
            ScenarioStepType.LaunchProcess when string.IsNullOrWhiteSpace(step.PrimaryValue) => "Choose an application path for this step.",
            ScenarioStepType.OpenUrl when string.IsNullOrWhiteSpace(step.PrimaryValue) => "Add a website URL.",
            ScenarioStepType.RunCommand when string.IsNullOrWhiteSpace(step.PrimaryValue) => "Enter a command to run.",
            ScenarioStepType.CopyToClipboard when string.IsNullOrWhiteSpace(step.PrimaryValue) => "Clipboard text is empty.",
            ScenarioStepType.ActivateWindow when string.IsNullOrWhiteSpace(step.PrimaryValue) => "Enter part of the window title to focus.",
            _ => string.Empty
        };
    }

    private void EmitChanged(string message)
    {
        RefreshHeader();
        StepChanged?.Invoke(this, message);
    }
}
