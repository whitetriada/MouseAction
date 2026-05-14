using MouseAction.Forms.Controls;
using MouseAction.Models;

namespace MouseAction.Forms.Pages;

public sealed class ScenariosPage : EditorPageBase
{
    private readonly TextBox _searchTextBox = new();
    private readonly ListBox _scenarioList = new();
    private readonly Panel _scenarioLibraryHost = new() { Dock = DockStyle.Fill, BackColor = Color.Transparent };
    private readonly Panel _emptyLibraryPanel = new() { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };
    private readonly TextBox _scenarioNameTextBox = new();
    private readonly TextBox _scenarioDescriptionTextBox = new();
    private readonly CheckBox _scenarioEnabledCheckBox = new() { Text = "Scenario enabled", AutoSize = true };
    private readonly ComboBox _scenarioCategoryComboBox = new();
    private readonly Label _scenarioMetaLabel = new();
    private readonly Label _scenarioContextLabel = new();
    private readonly FlowLayoutPanel _stepBuilderFlow = new();
    private readonly Button _newScenarioButton = CreatePrimaryButton("+ New Scenario");
    private readonly Button _duplicateScenarioButton = CreateSecondaryButton("Duplicate");
    private readonly Button _deleteScenarioButton = CreateSecondaryButton("Delete");
    private readonly Button _addStepButton = CreatePrimaryButton("Add Step");
    private readonly ScenarioStepEditorControl _stepEditor = new();
    private AppConfiguration? _configuration;
    private List<ScenarioDefinition> _filteredScenarios = [];
    private int _selectedStepIndex = -1;
    private bool _bindingScenarioFields;

    public override string PageTitle => "My Scenarios";

    public override string PageSubtitle => "Your editable scenario library lives here. Templates create scenarios, and menus can run them.";

    public ScenariosPage()
    {
        BackColor = UiTheme.AppBackground;
        Dock = DockStyle.Fill;

        InitializeLibrary();
        InitializeScenarioHeader();
        InitializeStepBuilder();
        InitializeContextPanel();

        _stepEditor.StepChanged += (_, message) =>
        {
            RebuildStepCards();
            UpdateContextPanel();
            NotifyContentChanged(message);
        };

        Controls.Add(BuildLayout());
    }

    public override void BindData(AppConfiguration configuration, string configPath)
    {
        _configuration = configuration;
        var selectedScenarioId = SelectedScenario?.Id;
        RefreshScenarioLibrary(selectedScenarioId);
    }

    public string CreateScenarioFromScratch(string? name = null, string? description = null, bool notifyChange = true)
    {
        EnsureConfigurationLoaded();

        var scenario = new ScenarioDefinition
        {
            Name = BuildUniqueScenarioName(string.IsNullOrWhiteSpace(name) ? $"Scenario {_configuration!.Scenarios.Count + 1}" : name!),
            Description = description ?? "Describe what this scenario should help you do.",
            Category = string.Empty
        };

        _configuration!.Scenarios.Add(scenario);
        RefreshScenarioLibrary(scenario.Id);

        if (notifyChange)
        {
            NotifyContentChanged("Scenario created.");
        }

        return scenario.Id;
    }

    public string ImportScenario(ScenarioDefinition scenario, string? sourceName = null, bool notifyChange = true)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        EnsureConfigurationLoaded();

        scenario.Id = Guid.NewGuid().ToString("N");
        scenario.Name = BuildUniqueScenarioName(scenario.Name);
        _configuration!.Scenarios.Add(scenario);
        RefreshScenarioLibrary(scenario.Id);

        if (notifyChange)
        {
            var sourceLabel = string.IsNullOrWhiteSpace(sourceName) ? scenario.Name : sourceName;
            NotifyContentChanged($"Template '{sourceLabel}' became a new editable scenario.");
        }

        return scenario.Id;
    }

    public void FocusScenario(string? scenarioId)
    {
        if (_configuration is null)
        {
            return;
        }

        RefreshScenarioLibrary(scenarioId);
    }

    private ScenarioDefinition? SelectedScenario => _scenarioList.SelectedItem as ScenarioDefinition;

    private ScenarioStep? SelectedStep => SelectedScenario is not null
        && _selectedStepIndex >= 0
        && _selectedStepIndex < SelectedScenario.Steps.Count
            ? SelectedScenario.Steps[_selectedStepIndex]
            : null;

    private void InitializeLibrary()
    {
        _searchTextBox.Dock = DockStyle.Top;
        _searchTextBox.PlaceholderText = "Search scenarios";
        _searchTextBox.Margin = new Padding(0, 0, 0, 12);
        _searchTextBox.TextChanged += (_, _) => RefreshScenarioLibrary(SelectedScenario?.Id);

        _scenarioList.BorderStyle = BorderStyle.None;
        _scenarioList.Dock = DockStyle.Fill;
        _scenarioList.Font = new Font("Segoe UI", 10f, FontStyle.Regular);
        _scenarioList.BackColor = UiTheme.Surface;
        _scenarioList.ForeColor = UiTheme.TextPrimary;
        _scenarioList.DrawMode = DrawMode.OwnerDrawFixed;
        _scenarioList.ItemHeight = 64;
        _scenarioList.IntegralHeight = false;
        _scenarioList.DrawItem += ScenarioList_DrawItem;
        _scenarioList.SelectedIndexChanged += (_, _) => HandleScenarioSelectionChanged();

        _newScenarioButton.Click += (_, _) => CreateScenario();
        _duplicateScenarioButton.Click += (_, _) => DuplicateScenario();
        _deleteScenarioButton.Click += (_, _) => DeleteScenario();

        _scenarioLibraryHost.Controls.Add(_scenarioList);

        var emptyTitle = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 11f, FontStyle.Bold),
            ForeColor = UiTheme.TextPrimary,
            Text = "No scenarios yet"
        };
        var emptyText = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(220, 0),
            Font = new Font("Segoe UI", 9f, FontStyle.Regular),
            ForeColor = UiTheme.TextSecondary,
            Text = "Create your first scenario and start stacking actions like building blocks."
        };
        var emptyLayout = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = false,
            Padding = new Padding(18)
        };
        emptyLayout.Controls.Add(emptyTitle);
        emptyLayout.Controls.Add(emptyText);
        emptyLayout.Controls.Add(CreateInsetButton("Create first scenario", (_, _) => CreateScenario()));
        _emptyLibraryPanel.Controls.Add(emptyLayout);
    }

    private void InitializeScenarioHeader()
    {
        _scenarioNameTextBox.Dock = DockStyle.Top;
        _scenarioNameTextBox.Font = new Font("Segoe UI", 14f, FontStyle.Bold);
        _scenarioNameTextBox.TextChanged += (_, _) =>
        {
            if (_bindingScenarioFields || SelectedScenario is null)
            {
                return;
            }

            SelectedScenario.Name = _scenarioNameTextBox.Text;
            RefreshScenarioLibrary(SelectedScenario.Id);
            NotifyContentChanged("Scenario renamed.");
        };

        _scenarioDescriptionTextBox.Dock = DockStyle.Top;
        _scenarioDescriptionTextBox.Multiline = true;
        _scenarioDescriptionTextBox.Height = 68;
        _scenarioDescriptionTextBox.ScrollBars = ScrollBars.Vertical;
        _scenarioDescriptionTextBox.TextChanged += (_, _) =>
        {
            if (_bindingScenarioFields || SelectedScenario is null)
            {
                return;
            }

            SelectedScenario.Description = _scenarioDescriptionTextBox.Text;
            RefreshScenarioLibrary(SelectedScenario.Id);
            UpdateContextPanel();
            NotifyContentChanged("Scenario description updated.");
        };

        _scenarioEnabledCheckBox.CheckedChanged += (_, _) =>
        {
            if (_bindingScenarioFields || SelectedScenario is null)
            {
                return;
            }

            SelectedScenario.IsEnabled = _scenarioEnabledCheckBox.Checked;
            RefreshScenarioLibrary(SelectedScenario.Id);
            UpdateContextPanel();
            NotifyContentChanged("Scenario state updated.");
        };

        _scenarioCategoryComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _scenarioCategoryComboBox.Enabled = false;
        _scenarioCategoryComboBox.Items.AddRange(["General", "Work", "Meetings", "Coding", "Notes", "Research", "Browser", "Clipboard", "Break"]);
        _scenarioCategoryComboBox.SelectedIndex = 0;
        _scenarioCategoryComboBox.SelectedIndexChanged += (_, _) =>
        {
            if (_bindingScenarioFields || SelectedScenario is null || _scenarioCategoryComboBox.SelectedItem is null)
            {
                return;
            }

            SelectedScenario.Category = _scenarioCategoryComboBox.SelectedItem.ToString() == "General"
                ? string.Empty
                : _scenarioCategoryComboBox.SelectedItem.ToString()!;
            RefreshScenarioLibrary(SelectedScenario.Id);
            UpdateContextPanel();
            NotifyContentChanged("Scenario category updated.");
        };

        _duplicateScenarioButton.Enabled = false;
        _deleteScenarioButton.Enabled = false;
    }

    private void InitializeStepBuilder()
    {
        _stepBuilderFlow.Dock = DockStyle.Fill;
        _stepBuilderFlow.FlowDirection = FlowDirection.TopDown;
        _stepBuilderFlow.WrapContents = false;
        _stepBuilderFlow.AutoScroll = true;
        _stepBuilderFlow.Padding = new Padding(0);
        _stepBuilderFlow.Resize += (_, _) => ResizeStepCards();

        _addStepButton.Click += (_, _) => AddStep();
    }

    private void InitializeContextPanel()
    {
        _scenarioMetaLabel.AutoSize = true;
        _scenarioMetaLabel.Dock = DockStyle.Top;
        _scenarioMetaLabel.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
        _scenarioMetaLabel.ForeColor = UiTheme.TextSecondary;

        _scenarioContextLabel.AutoSize = true;
        _scenarioContextLabel.Dock = DockStyle.Top;
        _scenarioContextLabel.Font = new Font("Segoe UI", 8.75f, FontStyle.Regular);
        _scenarioContextLabel.ForeColor = UiTheme.TextSecondary;
        _scenarioContextLabel.Padding = new Padding(0, 10, 0, 12);
    }

    private Control BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24),
            ColumnCount = 3
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 290f));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 344f));

        root.Controls.Add(BuildLibraryColumn(), 0, 0);
        root.Controls.Add(BuildBuilderColumn(), 1, 0);
        root.Controls.Add(BuildContextColumn(), 2, 0);
        return root;
    }

    private Control BuildLibraryColumn()
    {
        var card = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(18) };

        var buttonFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 38,
            FlowDirection = FlowDirection.LeftToRight
        };
        buttonFlow.Controls.Add(_newScenarioButton);

        card.Controls.Add(_emptyLibraryPanel);
        card.Controls.Add(_scenarioLibraryHost);
        card.Controls.Add(buttonFlow);
        card.Controls.Add(_searchTextBox);
        card.Controls.Add(new SectionHeader
        {
            Title = "My Scenarios",
            Subtitle = "All of your editable scenarios live here, whether you made them from scratch or started from a template."
        });

        return card;
    }

    private Control BuildBuilderColumn()
    {
        var shell = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };
        shell.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var headerCard = new CardPanel
        {
            Dock = DockStyle.Top,
            Padding = new Padding(18),
            Margin = new Padding(0, 0, 0, 16)
        };

        var headerLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2
        };
        headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 176f));

        var leftFields = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true
        };
        leftFields.Controls.Add(CreateFieldLabel("Scenario name"));
        leftFields.Controls.Add(_scenarioNameTextBox);
        leftFields.Controls.Add(CreateSpacer(8));
        leftFields.Controls.Add(CreateFieldLabel("Description"));
        leftFields.Controls.Add(_scenarioDescriptionTextBox);

        var rightFields = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            Padding = new Padding(12, 0, 0, 0)
        };

        var iconPreview = new Label
        {
            Text = "SC",
            TextAlign = ContentAlignment.MiddleCenter,
            Width = 48,
            Height = 48,
            BackColor = UiTheme.AccentSoft,
            ForeColor = UiTheme.Accent,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            Margin = new Padding(0, 0, 0, 10)
        };
        rightFields.Controls.Add(iconPreview);
        rightFields.Controls.Add(CreateFieldLabel("Category"));
        rightFields.Controls.Add(_scenarioCategoryComboBox);
        rightFields.Controls.Add(CreateSpacer(8));
        rightFields.Controls.Add(_scenarioEnabledCheckBox);

        var actionFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 38,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 12, 0, 0)
        };
        actionFlow.Controls.Add(_duplicateScenarioButton);
        actionFlow.Controls.Add(_deleteScenarioButton);

        headerLayout.Controls.Add(leftFields, 0, 0);
        headerLayout.Controls.Add(rightFields, 1, 0);
        headerCard.Controls.Add(actionFlow);
        headerCard.Controls.Add(headerLayout);
        headerCard.Controls.Add(new SectionHeader
        {
            Title = "Scenario Header",
            Subtitle = "Name the scenario, explain what it does, and keep it ready for assignment in menus."
        });

        var builderCard = new CardPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18)
        };
        builderCard.Controls.Add(_stepBuilderFlow);
        builderCard.Controls.Add(BuildStepBuilderToolbar());
        builderCard.Controls.Add(new SectionHeader
        {
            Title = "Step Builder",
            Subtitle = "Build the scenario as a recipe. Each step below becomes part of the automation menus can run."
        });

        shell.Controls.Add(headerCard, 0, 0);
        shell.Controls.Add(builderCard, 0, 1);
        return shell;
    }

    private Control BuildContextColumn()
    {
        var card = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(18) };

        var metaCard = new CardPanel
        {
            Dock = DockStyle.Top,
            Padding = new Padding(16),
            Height = 126,
            BackColor = UiTheme.SurfaceMuted,
            Margin = new Padding(0, 0, 0, 14)
        };

        metaCard.Controls.Add(_scenarioContextLabel);
        metaCard.Controls.Add(_scenarioMetaLabel);
        metaCard.Controls.Add(new SectionHeader
        {
            Title = "Context",
            Subtitle = "Selected scenario details, step guidance, and menu-readiness."
        });

        card.Controls.Add(_stepEditor);
        card.Controls.Add(metaCard);
        return card;
    }

    private void RefreshScenarioLibrary(string? selectedScenarioId)
    {
        if (_configuration is null)
        {
            return;
        }

        var query = _searchTextBox.Text.Trim();
        _filteredScenarios = _configuration.Scenarios
            .Where(scenario =>
                string.IsNullOrWhiteSpace(query)
                || scenario.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
                || scenario.Description.Contains(query, StringComparison.OrdinalIgnoreCase)
                || GetScenarioCategoryLabel(scenario).Contains(query, StringComparison.OrdinalIgnoreCase))
            .ToList();

        _scenarioList.DataSource = null;
        _scenarioList.DisplayMember = nameof(ScenarioDefinition.Name);
        _scenarioList.DataSource = _filteredScenarios;

        _emptyLibraryPanel.Visible = _configuration.Scenarios.Count == 0;
        _scenarioLibraryHost.Visible = !_emptyLibraryPanel.Visible;

        SelectScenarioById(selectedScenarioId);
        HandleScenarioSelectionChanged();
    }

    private void HandleScenarioSelectionChanged()
    {
        _selectedStepIndex = SelectedScenario?.Steps.Count > 0 ? Math.Min(_selectedStepIndex < 0 ? 0 : _selectedStepIndex, SelectedScenario!.Steps.Count - 1) : -1;
        BindScenarioHeader();
        RebuildStepCards();
        UpdateContextPanel();
    }

    private void BindScenarioHeader()
    {
        _bindingScenarioFields = true;

        try
        {
            var scenario = SelectedScenario;
            var hasScenario = scenario is not null;

            _scenarioNameTextBox.Enabled = hasScenario;
            _scenarioDescriptionTextBox.Enabled = hasScenario;
            _scenarioEnabledCheckBox.Enabled = hasScenario;
            _scenarioCategoryComboBox.Enabled = hasScenario;
            _duplicateScenarioButton.Enabled = hasScenario;
            _deleteScenarioButton.Enabled = hasScenario;
            _addStepButton.Enabled = hasScenario;

            _scenarioNameTextBox.Text = scenario?.Name ?? string.Empty;
            _scenarioDescriptionTextBox.Text = scenario?.Description ?? string.Empty;
            _scenarioEnabledCheckBox.Checked = scenario?.IsEnabled ?? false;
            _scenarioCategoryComboBox.SelectedItem = string.IsNullOrWhiteSpace(scenario?.Category) ? "General" : scenario!.Category;
        }
        finally
        {
            _bindingScenarioFields = false;
        }
    }

    private void UpdateContextPanel()
    {
        var scenario = SelectedScenario;
        var step = SelectedStep;

        if (scenario is null)
        {
            _scenarioMetaLabel.Text = "No scenario selected";
            _scenarioContextLabel.Text = "Pick or create a scenario to edit it here, then assign it to a menu segment whenever you are ready.";
            _stepEditor.BindStep(null);
            return;
        }

        _scenarioMetaLabel.Text = $"{scenario.Steps.Count} step{(scenario.Steps.Count == 1 ? string.Empty : "s")} | {(scenario.IsEnabled ? "Enabled" : "Disabled")} | {GetScenarioCategoryLabel(scenario)} | Can be used in menus";
        _scenarioContextLabel.Text = step is null
            ? "Select a step card to edit only the fields that matter for that action. Menu segments can run this scenario once it is assigned."
            : $"Editing step {_selectedStepIndex + 1}: {EditorDisplayFormatter.GetStepFriendlyName(step.StepType)}";
        _stepEditor.BindStep(step);
    }

    private void RebuildStepCards()
    {
        _stepBuilderFlow.Controls.Clear();

        var scenario = SelectedScenario;
        if (scenario is null)
        {
            _stepBuilderFlow.Controls.Add(CreateBuilderEmptyState(
                "No scenario selected",
                "Choose a scenario from the left or create a new one from scratch to start building steps.",
                "Create scenario",
                (_, _) => CreateScenario()));
            ResizeStepCards();
            return;
        }

        if (scenario.Steps.Count == 0)
        {
            _stepBuilderFlow.Controls.Add(CreateBuilderEmptyState(
                "No steps yet",
                "Add your first step to turn this scenario into something menus can trigger later.",
                "Add first step",
                (_, _) => AddStep()));
        }
        else
        {
            for (var index = 0; index < scenario.Steps.Count; index++)
            {
                var stepIndex = index;
                var step = scenario.Steps[index];
                var card = new ScenarioStepCardControl
                {
                    StepIndex = index + 1,
                    Step = step,
                    Selected = index == _selectedStepIndex,
                    CanMoveUp = index > 0,
                    CanMoveDown = index < scenario.Steps.Count - 1
                };
                card.StepSelected += (_, _) => SelectStep(stepIndex);
                card.EditRequested += (_, _) => SelectStep(stepIndex);
                card.DuplicateRequested += (_, _) => DuplicateStep(stepIndex);
                card.DeleteRequested += (_, _) => DeleteStep(stepIndex);
                card.MoveUpRequested += (_, _) => MoveStep(stepIndex, -1);
                card.MoveDownRequested += (_, _) => MoveStep(stepIndex, 1);
                _stepBuilderFlow.Controls.Add(card);
            }
        }

        ResizeStepCards();
    }

    private void SelectStep(int stepIndex)
    {
        _selectedStepIndex = stepIndex;
        RebuildStepCards();
        UpdateContextPanel();
    }

    private void CreateScenario()
    {
        CreateScenarioFromScratch();
    }

    private void DuplicateScenario()
    {
        if (_configuration is null || SelectedScenario is null)
        {
            return;
        }

        var clone = SelectedScenario.CloneWithNewId();
        _configuration.Scenarios.Add(clone);
        RefreshScenarioLibrary(clone.Id);
        NotifyContentChanged("Scenario duplicated.");
    }

    private void DeleteScenario()
    {
        if (_configuration is null || SelectedScenario is null)
        {
            return;
        }

        var scenario = SelectedScenario;
        if (MessageBox.Show(
            $"Delete scenario '{scenario.Name}'?",
            "MouseAction",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        foreach (var menu in _configuration.Menus)
        {
            foreach (var item in menu.Items.Where(item => item.ScenarioId == scenario.Id))
            {
                item.ScenarioId = string.Empty;
            }
        }

        _configuration.Scenarios.Remove(scenario);
        RefreshScenarioLibrary(_configuration.Scenarios.FirstOrDefault()?.Id);
        NotifyContentChanged("Scenario deleted.");
    }

    private void AddStep()
    {
        var scenario = SelectedScenario;
        if (scenario is null)
        {
            return;
        }

        using var picker = new StepTypePickerDialog();
        if (picker.ShowDialog(FindForm()) != DialogResult.OK || picker.SelectedStepType is null)
        {
            return;
        }

        var step = CreateDefaultStep(picker.SelectedStepType.Value);
        scenario.Steps.Add(step);
        _selectedStepIndex = scenario.Steps.Count - 1;
        RebuildStepCards();
        UpdateContextPanel();
        NotifyContentChanged("Step added.");
    }

    private void DuplicateStep(int stepIndex)
    {
        var scenario = SelectedScenario;
        if (scenario is null || stepIndex < 0 || stepIndex >= scenario.Steps.Count)
        {
            return;
        }

        scenario.Steps.Insert(stepIndex + 1, scenario.Steps[stepIndex].Clone());
        _selectedStepIndex = stepIndex + 1;
        RebuildStepCards();
        UpdateContextPanel();
        NotifyContentChanged("Step duplicated.");
    }

    private void DeleteStep(int stepIndex)
    {
        var scenario = SelectedScenario;
        if (scenario is null || stepIndex < 0 || stepIndex >= scenario.Steps.Count)
        {
            return;
        }

        if (MessageBox.Show(
            $"Delete step {stepIndex + 1}?",
            "MouseAction",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        scenario.Steps.RemoveAt(stepIndex);
        _selectedStepIndex = scenario.Steps.Count == 0 ? -1 : Math.Min(stepIndex, scenario.Steps.Count - 1);
        RebuildStepCards();
        UpdateContextPanel();
        NotifyContentChanged("Step deleted.");
    }

    private void MoveStep(int stepIndex, int delta)
    {
        var scenario = SelectedScenario;
        if (scenario is null)
        {
            return;
        }

        var targetIndex = stepIndex + delta;
        if (stepIndex < 0 || targetIndex < 0 || stepIndex >= scenario.Steps.Count || targetIndex >= scenario.Steps.Count)
        {
            return;
        }

        var step = scenario.Steps[stepIndex];
        scenario.Steps.RemoveAt(stepIndex);
        scenario.Steps.Insert(targetIndex, step);
        _selectedStepIndex = targetIndex;
        RebuildStepCards();
        UpdateContextPanel();
        NotifyContentChanged("Step order updated.");
    }

    private void SelectScenarioById(string? scenarioId)
    {
        if (_scenarioList.Items.Count == 0)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(scenarioId))
        {
            for (var index = 0; index < _scenarioList.Items.Count; index++)
            {
                if (_scenarioList.Items[index] is ScenarioDefinition scenario && scenario.Id == scenarioId)
                {
                    _scenarioList.SelectedIndex = index;
                    return;
                }
            }
        }

        _scenarioList.SelectedIndex = 0;
    }

    private void ScenarioList_DrawItem(object? sender, DrawItemEventArgs e)
    {
        e.DrawBackground();

        if (e.Index < 0 || e.Index >= _scenarioList.Items.Count)
        {
            return;
        }

        var scenario = (ScenarioDefinition)_scenarioList.Items[e.Index];
        var isSelected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        var background = isSelected ? UiTheme.AccentSoft : UiTheme.Surface;
        var accent = isSelected ? UiTheme.Accent : UiTheme.TextSecondary;
        var textColor = isSelected ? UiTheme.Accent : UiTheme.TextPrimary;

        using var backgroundBrush = new SolidBrush(background);
        using var titleBrush = new SolidBrush(textColor);
        using var metaBrush = new SolidBrush(UiTheme.TextSecondary);
        using var glyphBrush = new SolidBrush(isSelected ? UiTheme.Accent : UiTheme.AccentSoft);
        using var glyphTextBrush = new SolidBrush(isSelected ? Color.White : UiTheme.Accent);
        using var titleFont = new Font("Segoe UI", 10f, FontStyle.Bold);
        using var metaFont = new Font("Segoe UI", 8.7f, FontStyle.Regular);
        using var glyphFont = new Font("Segoe UI", 8.5f, FontStyle.Bold);

        var bounds = Rectangle.Inflate(e.Bounds, -4, -4);
        e.Graphics.FillRectangle(backgroundBrush, bounds);

        var glyphRect = new Rectangle(bounds.Left + 10, bounds.Top + 10, 38, 38);
        e.Graphics.FillRectangle(glyphBrush, glyphRect);
        e.Graphics.DrawString("SC", glyphFont, glyphTextBrush, glyphRect, new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        });

        var titleX = glyphRect.Right + 10;
        var metaText = string.IsNullOrWhiteSpace(scenario.Description)
            ? $"{scenario.Steps.Count} step{(scenario.Steps.Count == 1 ? string.Empty : "s")} | {GetScenarioCategoryLabel(scenario)}"
            : $"{GetScenarioCategoryLabel(scenario)} | {EditorDisplayFormatter.Shorten(scenario.Description, 28)}";

        e.Graphics.DrawString(scenario.Name, titleFont, titleBrush, titleX, bounds.Top + 8);
        e.Graphics.DrawString(metaText, metaFont, metaBrush, titleX, bounds.Top + 30);

        using var statusPen = new Pen(accent, 2f);
        e.Graphics.DrawLine(statusPen, bounds.Left, bounds.Top, bounds.Left, bounds.Bottom);
    }

    private Control CreateBuilderEmptyState(string title, string description, string buttonText, EventHandler onClick)
    {
        var card = new CardPanel
        {
            Height = 148,
            Padding = new Padding(18),
            Margin = new Padding(0, 0, 0, 12)
        };

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false
        };
        flow.Controls.Add(new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 11f, FontStyle.Bold),
            ForeColor = UiTheme.TextPrimary,
            Text = title
        });
        flow.Controls.Add(new Label
        {
            AutoSize = true,
            MaximumSize = new Size(520, 0),
            Font = new Font("Segoe UI", 9f, FontStyle.Regular),
            ForeColor = UiTheme.TextSecondary,
            Margin = new Padding(0, 8, 0, 12),
            Text = description
        });
        flow.Controls.Add(CreateInsetButton(buttonText, onClick));
        card.Controls.Add(flow);
        return card;
    }

    private Control BuildStepBuilderToolbar()
    {
        var toolbar = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 42,
            ColumnCount = 2,
            Padding = new Padding(0, 0, 0, 12)
        };
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var hintLabel = new Label
        {
            AutoSize = true,
            Dock = DockStyle.Left,
            Font = new Font("Segoe UI", 8.9f, FontStyle.Regular),
            ForeColor = UiTheme.TextSecondary,
            Text = "Add the next building block, then fine-tune its fields on the right."
        };

        toolbar.Controls.Add(hintLabel, 0, 0);
        toolbar.Controls.Add(_addStepButton, 1, 0);
        return toolbar;
    }

    private void ResizeStepCards()
    {
        var targetWidth = Math.Max(340, _stepBuilderFlow.ClientSize.Width - 26);

        foreach (Control control in _stepBuilderFlow.Controls)
        {
            control.Width = targetWidth;
        }
    }

    private void EnsureConfigurationLoaded()
    {
        if (_configuration is null)
        {
            throw new InvalidOperationException("ScenariosPage is not bound to a configuration yet.");
        }
    }

    private string BuildUniqueScenarioName(string baseName)
    {
        EnsureConfigurationLoaded();

        var existingNames = _configuration!.Scenarios
            .Select(scenario => scenario.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (!existingNames.Contains(baseName))
        {
            return baseName;
        }

        var suffix = 2;
        while (existingNames.Contains($"{baseName} {suffix}"))
        {
            suffix++;
        }

        return $"{baseName} {suffix}";
    }

    private static string GetScenarioCategoryLabel(ScenarioDefinition scenario)
    {
        return string.IsNullOrWhiteSpace(scenario.Category) ? "General" : scenario.Category;
    }

    private static ScenarioStep CreateDefaultStep(ScenarioStepType stepType)
    {
        return stepType switch
        {
            ScenarioStepType.Delay => new ScenarioStep { StepType = stepType, DelayMilliseconds = 500 },
            ScenarioStepType.SendKeys => new ScenarioStep { StepType = stepType, PrimaryValue = "^s" },
            ScenarioStepType.MouseClick => new ScenarioStep { StepType = stepType, PrimaryValue = "left" },
            ScenarioStepType.LaunchProcess => new ScenarioStep { StepType = stepType, PrimaryValue = "notepad.exe" },
            ScenarioStepType.InsertText => new ScenarioStep { StepType = stepType, PrimaryValue = "Hello from MouseAction" },
            ScenarioStepType.OpenUrl => new ScenarioStep { StepType = stepType, PrimaryValue = "https://example.com" },
            ScenarioStepType.RunCommand => new ScenarioStep { StepType = stepType, PrimaryValue = "echo Hello", SecondaryValue = string.Empty },
            ScenarioStepType.CopyToClipboard => new ScenarioStep { StepType = stepType, PrimaryValue = "Copied from MouseAction" },
            ScenarioStepType.PasteClipboard => new ScenarioStep { StepType = stepType },
            ScenarioStepType.ActivateWindow => new ScenarioStep { StepType = stepType, PrimaryValue = "Chrome" },
            _ => new ScenarioStep { StepType = stepType }
        };
    }

    private static Label CreateFieldLabel(string text)
    {
        return new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
            ForeColor = UiTheme.TextPrimary,
            Text = text,
            Margin = new Padding(0)
        };
    }

    private static Control CreateSpacer(int height)
    {
        return new Panel { Height = height, Width = 10 };
    }

    private static Button CreatePrimaryButton(string text)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            FlatStyle = FlatStyle.Flat,
            UseVisualStyleBackColor = false,
            BackColor = UiTheme.Accent,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Padding = new Padding(14, 8, 14, 8),
            Margin = new Padding(0, 0, 10, 0)
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private static Button CreateSecondaryButton(string text)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            FlatStyle = FlatStyle.Flat,
            UseVisualStyleBackColor = false,
            BackColor = UiTheme.SurfaceMuted,
            ForeColor = UiTheme.TextPrimary,
            Font = new Font("Segoe UI", 9f, FontStyle.Regular),
            Padding = new Padding(12, 8, 12, 8),
            Margin = new Padding(0, 0, 10, 0)
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private static Button CreateInsetButton(string text, EventHandler onClick)
    {
        var button = CreatePrimaryButton(text);
        button.Click += onClick;
        return button;
    }
}
