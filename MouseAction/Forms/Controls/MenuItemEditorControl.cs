using System.ComponentModel;
using MouseAction.Models;

namespace MouseAction.Forms.Controls;

public sealed class MenuItemEditorControl : UserControl
{
    private readonly CardPanel _card = new() { Dock = DockStyle.Fill, Padding = new Padding(18) };
    private readonly Label _segmentNameLabel = new();
    private readonly Label _summaryLabel = new();
    private readonly Label _validationLabel = new();
    private readonly Panel _editorHost = new() { Dock = DockStyle.Fill, BackColor = Color.Transparent };
    private readonly Button _duplicateButton = CreateInlineButton("Duplicate");
    private readonly Button _deleteButton = CreateInlineButton("Delete");
    private readonly Button _moveUpButton = CreateInlineButton("Move Up");
    private readonly Button _moveDownButton = CreateInlineButton("Move Down");
    private MenuItemDefinition? _item;
    private IReadOnlyList<ScenarioDefinition> _scenarios = [];
    private int _segmentIndex = -1;
    private int _segmentCount;

    public event EventHandler<string>? ItemChanged;
    public event EventHandler? DuplicateRequested;
    public event EventHandler? DeleteRequested;
    public event EventHandler? MoveUpRequested;
    public event EventHandler? MoveDownRequested;
    public event EventHandler? NewScenarioRequested;

    public MenuItemEditorControl()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.Transparent;

        _segmentNameLabel.Dock = DockStyle.Top;
        _segmentNameLabel.AutoSize = true;
        _segmentNameLabel.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
        _segmentNameLabel.ForeColor = UiTheme.TextPrimary;

        _summaryLabel.Dock = DockStyle.Top;
        _summaryLabel.AutoSize = true;
        _summaryLabel.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
        _summaryLabel.ForeColor = UiTheme.TextSecondary;
        _summaryLabel.Padding = new Padding(0, 6, 0, 0);

        _validationLabel.Dock = DockStyle.Top;
        _validationLabel.AutoSize = true;
        _validationLabel.Font = new Font("Segoe UI", 8.75f, FontStyle.Regular);
        _validationLabel.ForeColor = Color.Firebrick;
        _validationLabel.Padding = new Padding(0, 10, 0, 8);

        _duplicateButton.Click += (_, _) => DuplicateRequested?.Invoke(this, EventArgs.Empty);
        _deleteButton.Click += (_, _) => DeleteRequested?.Invoke(this, EventArgs.Empty);
        _moveUpButton.Click += (_, _) => MoveUpRequested?.Invoke(this, EventArgs.Empty);
        _moveDownButton.Click += (_, _) => MoveDownRequested?.Invoke(this, EventArgs.Empty);

        var buttonFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 38,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0, 8, 0, 0)
        };
        buttonFlow.Controls.Add(_duplicateButton);
        buttonFlow.Controls.Add(_deleteButton);
        buttonFlow.Controls.Add(_moveUpButton);
        buttonFlow.Controls.Add(_moveDownButton);

        _card.Controls.Add(_editorHost);
        _card.Controls.Add(_validationLabel);
        _card.Controls.Add(buttonFlow);
        _card.Controls.Add(_summaryLabel);
        _card.Controls.Add(_segmentNameLabel);
        _card.Controls.Add(new SectionHeader
        {
            Title = "Selected Segment",
            Subtitle = "Edit the label, look, and action using focused controls."
        });

        Controls.Add(_card);
        BindItem(null, [], -1, 0);
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public MenuItemDefinition? Item => _item;

    public void BindItem(MenuItemDefinition? item, IReadOnlyList<ScenarioDefinition> scenarios, int segmentIndex, int segmentCount)
    {
        _item = item;
        _scenarios = scenarios;
        _segmentIndex = segmentIndex;
        _segmentCount = segmentCount;
        RebuildEditor();
    }

    private void RebuildEditor()
    {
        _editorHost.Controls.Clear();
        RefreshHeader();

        if (_item is null)
        {
            _editorHost.Controls.Add(CreateInfoLabel("Pick a segment from the wheel preview or the segment list to edit it here."));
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

        flow.Controls.Add(CreateBasicsEditor());
        flow.Controls.Add(CreateActionEditor());
        _editorHost.Controls.Add(flow);
    }

    private void RefreshHeader()
    {
        if (_item is null)
        {
            _segmentNameLabel.Text = "No segment selected";
            _summaryLabel.Text = "Choose a segment to see its label, color, and action settings.";
            _validationLabel.Text = string.Empty;
            _duplicateButton.Enabled = false;
            _deleteButton.Enabled = false;
            _moveUpButton.Enabled = false;
            _moveDownButton.Enabled = false;
            return;
        }

        _segmentNameLabel.Text = $"Segment {_segmentIndex + 1}: {(string.IsNullOrWhiteSpace(_item.Title) ? "Untitled segment" : _item.Title)}";
        _summaryLabel.Text = EditorDisplayFormatter.BuildMenuItemSummary(_item, ResolveScenario);
        _validationLabel.Text = BuildValidationMessage(_item);
        _duplicateButton.Enabled = true;
        _deleteButton.Enabled = true;
        _moveUpButton.Enabled = _segmentIndex > 0;
        _moveDownButton.Enabled = _segmentIndex >= 0 && _segmentIndex < _segmentCount - 1;
    }

    private Control CreateBasicsEditor()
    {
        var card = CreateFieldStackCard("Segment basics", "Set the visible label, icon, color, and action type for this slice of the wheel.");
        var flow = (FlowLayoutPanel)card.Controls[0];

        var titleBox = CreateTextBox(_item?.Title ?? string.Empty);
        titleBox.TextChanged += (_, _) =>
        {
            if (_item is null)
            {
                return;
            }

            _item.Title = titleBox.Text;
            EmitChanged("Segment label updated.");
        };
        flow.Controls.Add(CreateFieldPanel("Label", titleBox));

        var iconBox = CreateTextBox(_item?.IconPath ?? string.Empty);
        iconBox.TextChanged += (_, _) =>
        {
            if (_item is null)
            {
                return;
            }

            _item.IconPath = iconBox.Text;
            EmitChanged("Segment icon updated.");
        };
        var browseIconButton = CreateInlineButton("Browse");
        browseIconButton.Click += (_, _) =>
        {
            if (_item is null)
            {
                return;
            }

            using var dialog = new OpenFileDialog
            {
                Filter = "Image files|*.png;*.jpg;*.jpeg;*.bmp;*.ico|All files|*.*"
            };
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
            {
                return;
            }

            _item.IconPath = dialog.FileName;
            iconBox.Text = dialog.FileName;
            EmitChanged("Segment icon updated.");
        };
        flow.Controls.Add(CreateFieldPanel("Icon", iconBox, browseIconButton));

        var colorRow = new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };
        var colorPresetCombo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 160
        };
        colorPresetCombo.DisplayMember = nameof(ColorOption.Name);
        colorPresetCombo.Items.AddRange(ColorOptions.Cast<object>().ToArray());

        var matchingColor = ColorOptions.FirstOrDefault(option => option.Hex.Equals(_item?.ColorHex ?? string.Empty, StringComparison.OrdinalIgnoreCase));
        if (matchingColor is not null)
        {
            colorPresetCombo.SelectedItem = matchingColor;
        }
        else if (colorPresetCombo.Items.Count > 0)
        {
            colorPresetCombo.SelectedIndex = 0;
        }

        var colorSwatch = new Panel
        {
            Width = 28,
            Height = 28,
            Margin = new Padding(8, 0, 8, 0),
            BackColor = EditorDisplayFormatter.ParseColorHex(_item?.ColorHex, UiTheme.Accent)
        };

        colorPresetCombo.SelectedIndexChanged += (_, _) =>
        {
            if (_item is null || colorPresetCombo.SelectedItem is not ColorOption option)
            {
                return;
            }

            _item.ColorHex = option.Hex;
            colorSwatch.BackColor = EditorDisplayFormatter.ParseColorHex(option.Hex, UiTheme.Accent);
            EmitChanged("Segment color updated.");
        };

        var pickColorButton = CreateInlineButton("Pick");
        pickColorButton.Click += (_, _) =>
        {
            if (_item is null)
            {
                return;
            }

            using var dialog = new ColorDialog
            {
                FullOpen = true,
                Color = EditorDisplayFormatter.ParseColorHex(_item.ColorHex, UiTheme.Accent)
            };
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
            {
                return;
            }

            _item.ColorHex = ColorTranslator.ToHtml(dialog.Color);
            colorSwatch.BackColor = dialog.Color;
            var knownOption = ColorOptions.FirstOrDefault(option => option.Hex.Equals(_item.ColorHex, StringComparison.OrdinalIgnoreCase));
            if (knownOption is not null)
            {
                colorPresetCombo.SelectedItem = knownOption;
            }

            EmitChanged("Segment color updated.");
        };

        colorRow.Controls.Add(colorPresetCombo);
        colorRow.Controls.Add(colorSwatch);
        colorRow.Controls.Add(pickColorButton);
        flow.Controls.Add(CreateFieldPanel("Color", colorRow));

        var enabledCheckBox = new CheckBox
        {
            AutoSize = true,
            Text = "Segment enabled",
            Checked = _item?.IsEnabled ?? false,
            Font = new Font("Segoe UI", 9f, FontStyle.Regular),
            ForeColor = UiTheme.TextPrimary
        };
        enabledCheckBox.CheckedChanged += (_, _) =>
        {
            if (_item is null)
            {
                return;
            }

            _item.IsEnabled = enabledCheckBox.Checked;
            EmitChanged("Segment state updated.");
        };
        flow.Controls.Add(enabledCheckBox);

        var actionCombo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 220
        };
        actionCombo.DisplayMember = nameof(ActionOption.DisplayName);
        actionCombo.Items.AddRange(ActionOptions.Cast<object>().ToArray());
        var selectedAction = ActionOptions.FirstOrDefault(option => option.ActionType == (_item?.ActionType ?? MenuItemActionType.None))
            ?? ActionOptions.First(option => option.ActionType == MenuItemActionType.InsertText);
        actionCombo.SelectedItem = selectedAction;
        actionCombo.SelectedIndexChanged += (_, _) =>
        {
            if (_item is null || actionCombo.SelectedItem is not ActionOption option || _item.ActionType == option.ActionType)
            {
                return;
            }

            _item.ActionType = option.ActionType;
            ApplySuggestedDefaults(_item);
            RebuildEditor();
            EmitChanged("Segment action updated.");
        };
        flow.Controls.Add(CreateFieldPanel("Action type", actionCombo));

        return card;
    }

    private Control CreateActionEditor()
    {
        if (_item is null)
        {
            return CreateInfoCard("Select a segment to configure its action.");
        }

        return _item.ActionType switch
        {
            MenuItemActionType.RunScenario => CreateRunScenarioEditor(),
            MenuItemActionType.LaunchApplication => CreateOpenAppEditor(),
            MenuItemActionType.InsertText => CreateTextEditor("Text to type", value =>
            {
                _item.PrimaryValue = value;
                EmitChanged("Segment action updated.");
            }, _item.PrimaryValue, "This text will be typed into the focused app when the segment runs."),
            MenuItemActionType.SendShortcut => CreateSingleLineEditor("Shortcut", _item.PrimaryValue, value =>
            {
                _item.PrimaryValue = value;
                EmitChanged("Segment action updated.");
            }, "Example: ^+v for Ctrl+Shift+V or ^s for Ctrl+S."),
            MenuItemActionType.RunCommand => CreateRunCommandEditor(),
            MenuItemActionType.OpenUrl => CreateSingleLineEditor("Website URL", _item.PrimaryValue, value =>
            {
                _item.PrimaryValue = value;
                EmitChanged("Segment action updated.");
            }, "Example: https://example.com"),
            _ => CreateInfoCard("Choose an action type to configure what this segment should do.")
        };
    }

    private Control CreateRunScenarioEditor()
    {
        var card = CreateFieldStackCard("Run scenario", "Pick one of your existing scenarios or create a new one from scratch for this segment.");
        var flow = (FlowLayoutPanel)card.Controls[0];

        var scenarioCombo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 220,
            DisplayMember = nameof(ScenarioDefinition.Name)
        };
        scenarioCombo.Items.AddRange(_scenarios.Cast<object>().ToArray());

        var selectedScenario = ResolveScenario(_item?.ScenarioId);
        if (selectedScenario is not null)
        {
            scenarioCombo.SelectedItem = selectedScenario;
        }
        else if (scenarioCombo.Items.Count > 0)
        {
            scenarioCombo.SelectedIndex = 0;
            if (_item is not null && scenarioCombo.SelectedItem is ScenarioDefinition firstScenario)
            {
                _item.ScenarioId = firstScenario.Id;
            }
        }

        scenarioCombo.SelectedIndexChanged += (_, _) =>
        {
            if (_item is null || scenarioCombo.SelectedItem is not ScenarioDefinition scenario)
            {
                return;
            }

            _item.ScenarioId = scenario.Id;
            EmitChanged("Segment action updated.");
        };
        flow.Controls.Add(CreateFieldPanel("Scenario", scenarioCombo));

        var createScenarioButton = CreateInlineButton("+ New Scenario");
        createScenarioButton.Click += (_, _) => NewScenarioRequested?.Invoke(this, EventArgs.Empty);
        flow.Controls.Add(createScenarioButton);

        var scenarioSummary = ResolveScenario(_item?.ScenarioId) ?? scenarioCombo.SelectedItem as ScenarioDefinition;
        flow.Controls.Add(CreateInfoCard(scenarioSummary is null
            ? "No scenario selected yet. Create one now and this segment can be linked to it right away."
            : string.IsNullOrWhiteSpace(scenarioSummary.Description)
                ? $"{scenarioSummary.Steps.Count} step{(scenarioSummary.Steps.Count == 1 ? string.Empty : "s")} ready to run from this menu."
                : $"{scenarioSummary.Description} This segment will run that scenario when selected."));

        return card;
    }

    private Control CreateOpenAppEditor()
    {
        var card = CreateFieldStackCard("Open app", "Launch an application with optional arguments and working directory.");
        var flow = (FlowLayoutPanel)card.Controls[0];

        var pathBox = CreateTextBox(_item?.PrimaryValue ?? string.Empty);
        pathBox.TextChanged += (_, _) =>
        {
            if (_item is null)
            {
                return;
            }

            _item.PrimaryValue = pathBox.Text;
            EmitChanged("Segment action updated.");
        };

        var browseButton = CreateInlineButton("Browse");
        browseButton.Click += (_, _) =>
        {
            if (_item is null)
            {
                return;
            }

            using var dialog = new OpenFileDialog();
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
            {
                return;
            }

            _item.PrimaryValue = dialog.FileName;
            pathBox.Text = dialog.FileName;
            EmitChanged("Segment action updated.");
        };
        flow.Controls.Add(CreateFieldPanel("Application path", pathBox, browseButton));

        var argsBox = CreateTextBox(_item?.SecondaryValue ?? string.Empty);
        argsBox.TextChanged += (_, _) =>
        {
            if (_item is null)
            {
                return;
            }

            _item.SecondaryValue = argsBox.Text;
            EmitChanged("Segment action updated.");
        };
        flow.Controls.Add(CreateFieldPanel("Arguments", argsBox));

        var workingDirBox = CreateTextBox(_item?.WorkingDirectory ?? string.Empty);
        workingDirBox.TextChanged += (_, _) =>
        {
            if (_item is null)
            {
                return;
            }

            _item.WorkingDirectory = workingDirBox.Text;
            EmitChanged("Segment action updated.");
        };
        var folderButton = CreateInlineButton("Browse");
        folderButton.Click += (_, _) =>
        {
            if (_item is null)
            {
                return;
            }

            using var dialog = new FolderBrowserDialog();
            if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
            {
                return;
            }

            _item.WorkingDirectory = dialog.SelectedPath;
            workingDirBox.Text = dialog.SelectedPath;
            EmitChanged("Segment action updated.");
        };
        flow.Controls.Add(CreateFieldPanel("Working directory", workingDirBox, folderButton));

        return card;
    }

    private Control CreateRunCommandEditor()
    {
        var card = CreateFieldStackCard("Run command", "Use a command or script plus optional arguments without exposing raw storage fields.");
        var flow = (FlowLayoutPanel)card.Controls[0];

        var commandBox = CreateTextBox(_item?.PrimaryValue ?? string.Empty);
        commandBox.TextChanged += (_, _) =>
        {
            if (_item is null)
            {
                return;
            }

            _item.PrimaryValue = commandBox.Text;
            EmitChanged("Segment action updated.");
        };
        flow.Controls.Add(CreateFieldPanel("Command", commandBox));

        var argsBox = CreateTextBox(_item?.SecondaryValue ?? string.Empty);
        argsBox.TextChanged += (_, _) =>
        {
            if (_item is null)
            {
                return;
            }

            _item.SecondaryValue = argsBox.Text;
            EmitChanged("Segment action updated.");
        };
        flow.Controls.Add(CreateFieldPanel("Arguments", argsBox));

        var workingDirBox = CreateTextBox(_item?.WorkingDirectory ?? string.Empty);
        workingDirBox.TextChanged += (_, _) =>
        {
            if (_item is null)
            {
                return;
            }

            _item.WorkingDirectory = workingDirBox.Text;
            EmitChanged("Segment action updated.");
        };
        flow.Controls.Add(CreateFieldPanel("Working directory", workingDirBox));
        flow.Controls.Add(CreateHelperLabel("Built-in shell commands can still be written directly in the Command field if you prefer a full command line."));

        return card;
    }

    private Control CreateTextEditor(string label, Action<string> onChanged, string initialValue, string helperText)
    {
        var textBox = new TextBox
        {
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            Width = 248,
            Height = 110,
            Text = initialValue
        };
        textBox.TextChanged += (_, _) => onChanged(textBox.Text);

        var card = CreateFieldStackCard(label, helperText);
        var flow = (FlowLayoutPanel)card.Controls[0];
        flow.Controls.Add(textBox);
        return card;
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
            Width = 274,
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
            MaximumSize = new Size(230, 0),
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
            Width = 274,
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
            MaximumSize = new Size(230, 0),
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

        var titleLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
            ForeColor = UiTheme.TextPrimary,
            Text = label,
            Margin = new Padding(0, 0, 0, 4)
        };
        panel.Controls.Add(titleLabel, 0, 0);
        panel.SetColumnSpan(titleLabel, trailing is null ? 1 : 2);
        panel.Controls.Add(input, 0, 1);

        if (trailing is not null)
        {
            trailing.Margin = new Padding(8, 0, 0, 0);
            panel.Controls.Add(trailing, 1, 1);
        }

        return panel;
    }

    private static Control CreateInfoCard(string text)
    {
        var card = new CardPanel
        {
            AutoSize = true,
            Width = 274,
            Padding = new Padding(14),
            BackColor = UiTheme.SurfaceMuted,
            Margin = new Padding(0, 4, 0, 0)
        };

        card.Controls.Add(new Label
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            MaximumSize = new Size(230, 0),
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

    private static Label CreateHelperLabel(string text)
    {
        return new Label
        {
            AutoSize = true,
            MaximumSize = new Size(230, 0),
            Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
            ForeColor = UiTheme.TextSecondary,
            Margin = new Padding(0, 2, 0, 0),
            Text = text
        };
    }

    private static TextBox CreateTextBox(string value)
    {
        return new TextBox
        {
            Width = 230,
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

    private string BuildValidationMessage(MenuItemDefinition item)
    {
        if (string.IsNullOrWhiteSpace(item.Title))
        {
            return "This segment does not have a label yet.";
        }

        return item.ActionType switch
        {
            MenuItemActionType.RunScenario when ResolveScenario(item.ScenarioId) is null => "Choose a scenario for this segment.",
            MenuItemActionType.LaunchApplication when string.IsNullOrWhiteSpace(item.PrimaryValue) => "Choose an application path to open.",
            MenuItemActionType.InsertText when string.IsNullOrWhiteSpace(item.PrimaryValue) => "Text content is empty right now.",
            MenuItemActionType.SendShortcut when string.IsNullOrWhiteSpace(item.PrimaryValue) => "Add a shortcut to press.",
            MenuItemActionType.RunCommand when string.IsNullOrWhiteSpace(item.PrimaryValue) => "Enter a command to run.",
            MenuItemActionType.OpenUrl when string.IsNullOrWhiteSpace(item.PrimaryValue) => "Add a website URL.",
            _ => string.Empty
        };
    }

    private ScenarioDefinition? ResolveScenario(string? scenarioId)
    {
        return _scenarios.FirstOrDefault(scenario => scenario.Id == scenarioId);
    }

    private static void ApplySuggestedDefaults(MenuItemDefinition item)
    {
        switch (item.ActionType)
        {
            case MenuItemActionType.RunScenario:
                item.Title = string.IsNullOrWhiteSpace(item.Title) ? "Run scenario" : item.Title;
                break;
            case MenuItemActionType.LaunchApplication:
                item.Title = string.IsNullOrWhiteSpace(item.Title) ? "Open app" : item.Title;
                item.PrimaryValue = string.IsNullOrWhiteSpace(item.PrimaryValue) ? "notepad.exe" : item.PrimaryValue;
                break;
            case MenuItemActionType.InsertText:
                item.Title = string.IsNullOrWhiteSpace(item.Title) ? "Type text" : item.Title;
                item.PrimaryValue = string.IsNullOrWhiteSpace(item.PrimaryValue) ? "Hello from MouseAction" : item.PrimaryValue;
                break;
            case MenuItemActionType.SendShortcut:
                item.Title = string.IsNullOrWhiteSpace(item.Title) ? "Press shortcut" : item.Title;
                item.PrimaryValue = string.IsNullOrWhiteSpace(item.PrimaryValue) ? "^+v" : item.PrimaryValue;
                break;
            case MenuItemActionType.RunCommand:
                item.Title = string.IsNullOrWhiteSpace(item.Title) ? "Run command" : item.Title;
                item.PrimaryValue = string.IsNullOrWhiteSpace(item.PrimaryValue) ? "echo Hello" : item.PrimaryValue;
                break;
            case MenuItemActionType.OpenUrl:
                item.Title = string.IsNullOrWhiteSpace(item.Title) ? "Open website" : item.Title;
                item.PrimaryValue = string.IsNullOrWhiteSpace(item.PrimaryValue) ? "https://example.com" : item.PrimaryValue;
                break;
        }
    }

    private void EmitChanged(string message)
    {
        RefreshHeader();
        ItemChanged?.Invoke(this, message);
    }

    private sealed class ActionOption
    {
        public required string DisplayName { get; init; }

        public required MenuItemActionType ActionType { get; init; }
    }

    private sealed class ColorOption
    {
        public required string Name { get; init; }

        public required string Hex { get; init; }
    }

    private static IReadOnlyList<ActionOption> ActionOptions { get; } =
    [
        new ActionOption { DisplayName = "Choose action", ActionType = MenuItemActionType.None },
        new ActionOption { DisplayName = "Run scenario", ActionType = MenuItemActionType.RunScenario },
        new ActionOption { DisplayName = "Open app", ActionType = MenuItemActionType.LaunchApplication },
        new ActionOption { DisplayName = "Type text", ActionType = MenuItemActionType.InsertText },
        new ActionOption { DisplayName = "Press shortcut", ActionType = MenuItemActionType.SendShortcut },
        new ActionOption { DisplayName = "Run command", ActionType = MenuItemActionType.RunCommand },
        new ActionOption { DisplayName = "Open website", ActionType = MenuItemActionType.OpenUrl }
    ];

    private static IReadOnlyList<ColorOption> ColorOptions { get; } =
    [
        new ColorOption { Name = "Ocean Blue", Hex = "#4F8EF7" },
        new ColorOption { Name = "Forest Green", Hex = "#4CAF50" },
        new ColorOption { Name = "Sunset Orange", Hex = "#FB8C00" },
        new ColorOption { Name = "Rose Pink", Hex = "#E85D75" },
        new ColorOption { Name = "Deep Violet", Hex = "#7E57C2" },
        new ColorOption { Name = "Slate", Hex = "#546E7A" }
    ];
}
