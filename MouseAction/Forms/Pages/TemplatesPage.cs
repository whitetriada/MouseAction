using MouseAction.Forms.Controls;
using MouseAction.Forms.Templates;
using MouseAction.Models;

namespace MouseAction.Forms.Pages;

public sealed class TemplatesPage : EditorPageBase
{
    private readonly TextBox _searchTextBox = new();
    private readonly FlowLayoutPanel _chipFlow = new();
    private readonly Dictionary<string, Button> _filterButtons = [];
    private readonly Label _resultsLabel = new();
    private readonly Button _resetFiltersButton = CreateGhostButton("Reset filters");
    private readonly FlowLayoutPanel _templateFlow = new();
    private readonly Panel _templateLibraryHost = new() { Dock = DockStyle.Fill, BackColor = Color.Transparent };
    private readonly CardPanel _emptyLibraryPanel = new() { Dock = DockStyle.Fill, Visible = false, BackColor = Color.FromArgb(250, 252, 255), Padding = new Padding(22) };
    private readonly Label _libraryEmptyTitleLabel = new();
    private readonly Label _libraryEmptyBodyLabel = new();
    private readonly Panel _previewBodyPanel = new() { Dock = DockStyle.Fill, BackColor = Color.Transparent };
    private readonly Panel _previewEmptyPanel = new() { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };
    private readonly Label _previewEmptyTitleLabel = new();
    private readonly Label _previewEmptyBodyLabel = new();
    private readonly Label _detailTitleLabel = new();
    private readonly Label _detailDescriptionLabel = new();
    private readonly Label _detailMetaLabel = new();
    private readonly Label _detailStatusLabel = new();
    private readonly Label _detailImportLabel = new();
    private readonly Label _detailExistenceLabel = new();
    private readonly Label _stepSectionLabel = new() { Text = "Template Recipe" };
    private readonly Label _stepSectionHintLabel = new();
    private readonly FlowLayoutPanel _detailTagFlow = new();
    private readonly FlowLayoutPanel _stepFlow = new();
    private readonly Button _useTemplateButton = CreatePrimaryButton("Use Template");
    private readonly Button _duplicateToLibraryButton = CreateSecondaryButton("Add Another Copy");
    private readonly IReadOnlyList<ScenarioTemplateSeed> _templates = ScenarioTemplateCatalog.Templates;
    private AppConfiguration? _configuration;
    private List<ScenarioTemplateSeed> _filteredTemplates = [];
    private string _selectedFilter = "All";
    private string? _selectedTemplateKey;

    public override string PageTitle => "Templates";
    public override string PageSubtitle => "Optional starting points that create new editable scenarios in your library.";

    public event EventHandler<TemplateScenarioRequestedEventArgs>? TemplateScenarioRequested;

    public TemplatesPage()
    {
        BackColor = UiTheme.AppBackground;
        Dock = DockStyle.Fill;
        InitializeControls();
        Controls.Add(BuildLayout());
        RefreshFilterState();
        RefreshTemplateLibrary();
    }

    public override void BindData(AppConfiguration configuration, string configPath)
    {
        _configuration = configuration;
        RefreshTemplateLibrary();
    }

    private ScenarioTemplateSeed? SelectedTemplate => _templates.FirstOrDefault(template => template.Key == _selectedTemplateKey);

    private void InitializeControls()
    {
        _searchTextBox.PlaceholderText = "Search templates by name, description, or tag";
        _searchTextBox.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        _searchTextBox.TextChanged += (_, _) => RefreshTemplateLibrary();

        _resultsLabel.AutoSize = true;
        _resultsLabel.Font = new Font("Segoe UI", 8.75f, FontStyle.Regular);
        _resultsLabel.ForeColor = UiTheme.TextSecondary;
        _resultsLabel.Margin = new Padding(0, 0, 12, 0);

        _resetFiltersButton.Click += (_, _) => ResetFilters();

        _chipFlow.Dock = DockStyle.Top;
        _chipFlow.AutoSize = true;
        _chipFlow.FlowDirection = FlowDirection.LeftToRight;
        _chipFlow.WrapContents = true;
        _chipFlow.Padding = new Padding(0, 8, 0, 0);

        foreach (var filter in new[] { "All", "Popular", "Work", "Meetings", "Coding", "Break", "Notes", "Research" })
        {
            var chip = CreateFilterChip(filter, filter == _selectedFilter);
            chip.Click += (_, _) =>
            {
                _selectedFilter = filter;
                RefreshFilterState();
                RefreshTemplateLibrary();
            };
            _filterButtons[filter] = chip;
            _chipFlow.Controls.Add(chip);
        }

        _templateFlow.Dock = DockStyle.Fill;
        _templateFlow.AutoScroll = true;
        _templateFlow.WrapContents = true;
        _templateFlow.FlowDirection = FlowDirection.LeftToRight;
        _templateFlow.Padding = new Padding(4, 4, 4, 10);
        _templateLibraryHost.Controls.Add(_templateFlow);
        _emptyLibraryPanel.Controls.Add(BuildLibraryEmptyState());

        ConfigurePreviewLabels();
        _previewEmptyPanel.Controls.Add(BuildPreviewEmptyState());

        _useTemplateButton.Click += (_, _) => UseSelectedTemplate();
        _duplicateToLibraryButton.Click += (_, _) => UseSelectedTemplate();
    }

    private void ConfigurePreviewLabels()
    {
        _detailTitleLabel.AutoSize = true;
        _detailTitleLabel.Font = new Font("Segoe UI", 16f, FontStyle.Bold);
        _detailTitleLabel.ForeColor = UiTheme.TextPrimary;
        _detailTitleLabel.Dock = DockStyle.Top;

        _detailDescriptionLabel.AutoSize = true;
        _detailDescriptionLabel.MaximumSize = new Size(300, 0);
        _detailDescriptionLabel.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        _detailDescriptionLabel.ForeColor = UiTheme.TextSecondary;
        _detailDescriptionLabel.Padding = new Padding(0, 10, 0, 0);
        _detailDescriptionLabel.Dock = DockStyle.Top;

        _detailMetaLabel.AutoSize = true;
        _detailMetaLabel.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
        _detailMetaLabel.ForeColor = UiTheme.TextSecondary;
        _detailMetaLabel.Padding = new Padding(0, 12, 0, 0);
        _detailMetaLabel.Dock = DockStyle.Top;

        _detailStatusLabel.AutoSize = true;
        _detailStatusLabel.MaximumSize = new Size(300, 0);
        _detailStatusLabel.Font = new Font("Segoe UI", 8.75f, FontStyle.Regular);
        _detailStatusLabel.ForeColor = UiTheme.TextSecondary;
        _detailStatusLabel.Padding = new Padding(0, 12, 0, 0);
        _detailStatusLabel.Dock = DockStyle.Top;

        _detailImportLabel.AutoSize = true;
        _detailImportLabel.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
        _detailImportLabel.ForeColor = UiTheme.TextPrimary;
        _detailImportLabel.Dock = DockStyle.Top;

        _detailExistenceLabel.AutoSize = true;
        _detailExistenceLabel.MaximumSize = new Size(300, 0);
        _detailExistenceLabel.Font = new Font("Segoe UI", 8.75f, FontStyle.Regular);
        _detailExistenceLabel.ForeColor = UiTheme.TextSecondary;
        _detailExistenceLabel.Padding = new Padding(0, 8, 0, 0);
        _detailExistenceLabel.Dock = DockStyle.Top;

        _detailTagFlow.Dock = DockStyle.Top;
        _detailTagFlow.AutoSize = true;
        _detailTagFlow.WrapContents = true;
        _detailTagFlow.FlowDirection = FlowDirection.LeftToRight;
        _detailTagFlow.Padding = new Padding(0, 12, 0, 0);

        _stepSectionLabel.AutoSize = true;
        _stepSectionLabel.Dock = DockStyle.Top;
        _stepSectionLabel.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        _stepSectionLabel.ForeColor = UiTheme.TextPrimary;

        _stepSectionHintLabel.AutoSize = true;
        _stepSectionHintLabel.Dock = DockStyle.Top;
        _stepSectionHintLabel.Font = new Font("Segoe UI", 8.75f, FontStyle.Regular);
        _stepSectionHintLabel.ForeColor = UiTheme.TextSecondary;
        _stepSectionHintLabel.Padding = new Padding(0, 6, 0, 0);
        _stepSectionHintLabel.Text = "These are the human-readable steps that will be imported into your Scenarios page.";

        _stepFlow.Dock = DockStyle.Fill;
        _stepFlow.AutoScroll = true;
        _stepFlow.FlowDirection = FlowDirection.TopDown;
        _stepFlow.WrapContents = false;
        _stepFlow.Padding = new Padding(0, 10, 0, 0);
    }

    private Control BuildLayout()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24), ColumnCount = 1, RowCount = 2 };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        root.Controls.Add(BuildFilterCard(), 0, 0);
        root.Controls.Add(BuildContentShell(), 0, 1);
        return root;
    }

    private Control BuildFilterCard()
    {
        var card = new CardPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(20, 18, 20, 18),
            Margin = new Padding(0, 0, 0, 18),
            BackColor = Color.FromArgb(250, 252, 255),
            BorderColor = Color.FromArgb(236, 240, 247)
        };

        var topSearchLayout = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 3, Height = 34 };
        topSearchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        topSearchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        topSearchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        topSearchLayout.Controls.Add(_searchTextBox, 0, 0);
        topSearchLayout.Controls.Add(_resultsLabel, 1, 0);
        topSearchLayout.Controls.Add(_resetFiltersButton, 2, 0);

        card.Controls.Add(_chipFlow);
        card.Controls.Add(topSearchLayout);
        card.Controls.Add(new SectionHeader
        {
            Title = "Template Library",
            Subtitle = "Browse inspiration first. Using a template creates a normal scenario you can edit in My Scenarios."
        });
        return card;
    }

    private Control BuildContentShell()
    {
        var shell = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 404f));
        shell.Controls.Add(BuildLibraryCard(), 0, 0);
        shell.Controls.Add(BuildPreviewCard(), 1, 0);
        return shell;
    }

    private Control BuildLibraryCard()
    {
        var card = new CardPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            Margin = new Padding(0, 0, 18, 0),
            BackColor = Color.FromArgb(252, 253, 255),
            BorderColor = Color.FromArgb(238, 242, 248)
        };
        card.Controls.Add(_emptyLibraryPanel);
        card.Controls.Add(_templateLibraryHost);
        card.Controls.Add(new SectionHeader
        {
            Title = "Ready Scenarios",
            Subtitle = "Templates are just starting points. The real working copy always lives in My Scenarios."
        });
        return card;
    }

    private Control BuildPreviewCard()
    {
        var card = new CardPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18),
            BackColor = Color.White,
            BorderColor = Color.FromArgb(236, 240, 247)
        };

        var buttonFlow = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 42, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Padding = new Padding(0, 12, 0, 0) };
        buttonFlow.Controls.Add(_useTemplateButton);
        buttonFlow.Controls.Add(_duplicateToLibraryButton);

        var heroCard = new CardPanel
        {
            Dock = DockStyle.Top,
            Height = 196,
            Padding = new Padding(16),
            BackColor = Color.FromArgb(248, 250, 254),
            BorderColor = Color.FromArgb(242, 245, 250),
            Margin = new Padding(0, 0, 0, 12)
        };
        heroCard.Controls.Add(_detailStatusLabel);
        heroCard.Controls.Add(_detailTagFlow);
        heroCard.Controls.Add(_detailMetaLabel);
        heroCard.Controls.Add(_detailDescriptionLabel);
        heroCard.Controls.Add(_detailTitleLabel);

        var infoCard = new CardPanel
        {
            Dock = DockStyle.Top,
            Height = 116,
            Padding = new Padding(16),
            BackColor = Color.FromArgb(250, 252, 255),
            BorderColor = Color.FromArgb(242, 245, 250),
            Margin = new Padding(0, 0, 0, 12)
        };
        infoCard.Controls.Add(_detailExistenceLabel);
        infoCard.Controls.Add(_detailImportLabel);

        _previewBodyPanel.Controls.Add(_stepFlow);
        _previewBodyPanel.Controls.Add(_stepSectionHintLabel);
        _previewBodyPanel.Controls.Add(_stepSectionLabel);
        _previewBodyPanel.Controls.Add(infoCard);
        _previewBodyPanel.Controls.Add(heroCard);

        card.Controls.Add(buttonFlow);
        card.Controls.Add(_previewEmptyPanel);
        card.Controls.Add(_previewBodyPanel);
        card.Controls.Add(new SectionHeader
        {
            Title = "Template Preview",
            Subtitle = "See the recipe, import behavior, and current library status before creating a new editable scenario."
        });
        return card;
    }

    private void RefreshTemplateLibrary()
    {
        var query = _searchTextBox.Text.Trim();
        _filteredTemplates = _templates.Where(template => MatchesFilter(template) && MatchesSearch(template, query)).ToList();
        if (_filteredTemplates.Count == 0)
        {
            _selectedTemplateKey = null;
        }
        else if (SelectedTemplate is null || !_filteredTemplates.Any(template => template.Key == _selectedTemplateKey))
        {
            _selectedTemplateKey = _filteredTemplates[0].Key;
        }

        _resultsLabel.Text = $"{_filteredTemplates.Count} template{(_filteredTemplates.Count == 1 ? string.Empty : "s")}";
        _resetFiltersButton.Visible = !string.IsNullOrWhiteSpace(query) || _selectedFilter != "All";
        _libraryEmptyTitleLabel.Text = _filteredTemplates.Count == 0 && (!string.IsNullOrWhiteSpace(query) || _selectedFilter != "All")
            ? "No templates match this search"
            : "No templates available";
        _libraryEmptyBodyLabel.Text = _filteredTemplates.Count == 0 && (!string.IsNullOrWhiteSpace(query) || _selectedFilter != "All")
            ? "Try another search phrase or clear your current filter pills to bring the full template library back."
            : "Templates will appear here once the seeded library is available.";
        RebuildTemplateCards();
        UpdateDetailPanel();
    }

    private void RebuildTemplateCards()
    {
        _templateFlow.Controls.Clear();
        foreach (var template in _filteredTemplates)
        {
            var card = new ScenarioTemplateCardControl
            {
                Template = template,
                Selected = template.Key == _selectedTemplateKey,
                AppliedCount = GetAppliedCount(template)
            };
            card.TemplateSelected += (_, _) =>
            {
                _selectedTemplateKey = template.Key;
                RebuildTemplateCards();
                UpdateDetailPanel();
            };
            card.UseTemplateRequested += (_, _) =>
            {
                _selectedTemplateKey = template.Key;
                UseSelectedTemplate();
            };
            _templateFlow.Controls.Add(card);
        }
        _emptyLibraryPanel.Visible = _filteredTemplates.Count == 0;
        _templateLibraryHost.Visible = !_emptyLibraryPanel.Visible;
    }

    private void UpdateDetailPanel()
    {
        _detailTagFlow.Controls.Clear();
        _stepFlow.Controls.Clear();
        var template = SelectedTemplate;
        if (template is null)
        {
            _previewBodyPanel.Visible = false;
            _previewEmptyPanel.Visible = true;
            _previewEmptyTitleLabel.Text = _filteredTemplates.Count == 0 ? "No preview available" : "Choose a template";
            _previewEmptyBodyLabel.Text = _filteredTemplates.Count == 0
                ? "Nothing matches your current search or category filter. Reset the view to browse the full template library again."
                : "Preview stays here while you browse. Pick any template on the left to see what will be imported and whether it already exists in your library.";
            _useTemplateButton.Enabled = false;
            _duplicateToLibraryButton.Enabled = false;
            return;
        }

        _previewBodyPanel.Visible = true;
        _previewEmptyPanel.Visible = false;
        var appliedCount = GetAppliedCount(template);
        _detailTitleLabel.Text = template.Name;
        _detailDescriptionLabel.Text = template.Description;
        _detailMetaLabel.Text = $"{template.Steps.Count} step{(template.Steps.Count == 1 ? string.Empty : "s")} | {template.Category}";
        _detailStatusLabel.Text = appliedCount > 0
            ? $"Already in your library. Added {appliedCount} time{(appliedCount == 1 ? string.Empty : "s")} so far."
            : "Not imported yet. This will create the first editable copy in your scenario library.";
        _detailImportLabel.Text = "What happens when you use this template";
        _detailExistenceLabel.Text = appliedCount > 0
            ? "Using it again creates another editable copy. Nothing is overwritten, and the runtime flow stays exactly the same."
            : "MouseAction will add a regular scenario to your current config. You can then rename it, edit its steps, and assign it to a wheel segment.";
        _useTemplateButton.Enabled = _configuration is not null;
        _duplicateToLibraryButton.Enabled = _configuration is not null;

        foreach (var tag in template.Tags)
        {
            _detailTagFlow.Controls.Add(CreateTag(tag, template.AccentColorHex));
        }

        for (var index = 0; index < template.Steps.Count; index++)
        {
            _stepFlow.Controls.Add(CreateStepRow(index + 1, template.Steps[index]));
        }
    }

    private void UseSelectedTemplate()
    {
        if (SelectedTemplate is null)
        {
            return;
        }

        TemplateScenarioRequested?.Invoke(this, new TemplateScenarioRequestedEventArgs
        {
            TemplateName = SelectedTemplate.Name,
            Scenario = SelectedTemplate.CreateScenario()
        });
    }

    private void ResetFilters()
    {
        _selectedFilter = "All";
        _searchTextBox.Text = string.Empty;
        RefreshFilterState();
        RefreshTemplateLibrary();
    }

    private bool MatchesFilter(ScenarioTemplateSeed template) =>
        _selectedFilter == "All"
        || template.Category.Equals(_selectedFilter, StringComparison.OrdinalIgnoreCase)
        || template.Tags.Any(tag => tag.Equals(_selectedFilter, StringComparison.OrdinalIgnoreCase));

    private static bool MatchesSearch(ScenarioTemplateSeed template, string query) =>
        string.IsNullOrWhiteSpace(query)
        || template.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
        || template.Description.Contains(query, StringComparison.OrdinalIgnoreCase)
        || template.Tags.Any(tag => tag.Contains(query, StringComparison.OrdinalIgnoreCase));

    private void RefreshFilterState()
    {
        foreach (var pair in _filterButtons)
        {
            ApplyChipStyle(pair.Value, pair.Key == _selectedFilter);
        }
    }

    private int GetAppliedCount(ScenarioTemplateSeed template)
    {
        if (_configuration is null)
        {
            return 0;
        }

        return _configuration.Scenarios.Count(scenario =>
            scenario.Name.Equals(template.Name, StringComparison.OrdinalIgnoreCase)
            || scenario.Name.StartsWith($"{template.Name} ", StringComparison.OrdinalIgnoreCase));
    }

    private Control BuildLibraryEmptyState()
    {
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(0) };
        _libraryEmptyTitleLabel.AutoSize = true;
        _libraryEmptyTitleLabel.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
        _libraryEmptyTitleLabel.ForeColor = UiTheme.TextPrimary;
        _libraryEmptyTitleLabel.Text = "No templates match this view";
        _libraryEmptyBodyLabel.AutoSize = true;
        _libraryEmptyBodyLabel.MaximumSize = new Size(340, 0);
        _libraryEmptyBodyLabel.Font = new Font("Segoe UI", 9.2f, FontStyle.Regular);
        _libraryEmptyBodyLabel.ForeColor = UiTheme.TextSecondary;
        _libraryEmptyBodyLabel.Margin = new Padding(0, 10, 0, 14);
        _libraryEmptyBodyLabel.Text = "Try another search phrase or clear your current filter pills to bring the full template library back.";
        flow.Controls.Add(_libraryEmptyTitleLabel);
        flow.Controls.Add(_libraryEmptyBodyLabel);
        var resetButton = CreatePrimaryButton("Show all templates");
        resetButton.Click += (_, _) => ResetFilters();
        flow.Controls.Add(resetButton);
        return flow;
    }

    private Control BuildPreviewEmptyState()
    {
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(6, 10, 6, 0) };
        _previewEmptyTitleLabel.AutoSize = true;
        _previewEmptyTitleLabel.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
        _previewEmptyTitleLabel.ForeColor = UiTheme.TextPrimary;
        _previewEmptyTitleLabel.Text = "Choose a template";
        _previewEmptyBodyLabel.AutoSize = true;
        _previewEmptyBodyLabel.MaximumSize = new Size(300, 0);
        _previewEmptyBodyLabel.Font = new Font("Segoe UI", 9.2f, FontStyle.Regular);
        _previewEmptyBodyLabel.ForeColor = UiTheme.TextSecondary;
        _previewEmptyBodyLabel.Margin = new Padding(0, 10, 0, 12);
        _previewEmptyBodyLabel.Text = "Preview stays here while you browse. Pick any template on the left to see what will be imported and whether it already exists in your library.";
        flow.Controls.Add(_previewEmptyTitleLabel);
        flow.Controls.Add(_previewEmptyBodyLabel);
        var browseButton = CreateSecondaryButton("Browse templates");
        browseButton.Click += (_, _) => ResetFilters();
        flow.Controls.Add(browseButton);
        return flow;
    }

    private static string BuildPreviewStepTitle(ScenarioStep step) => step.StepType switch
    {
        ScenarioStepType.LaunchProcess => $"Open {BuildAppDisplayName(step.PrimaryValue)}",
        ScenarioStepType.Delay => $"Wait {step.DelayMilliseconds} ms",
        ScenarioStepType.InsertText => BuildTextActionTitle(step.PrimaryValue),
        ScenarioStepType.SendKeys => $"Press {BuildShortcutDisplay(step.PrimaryValue)}",
        ScenarioStepType.OpenUrl => $"Open website: {EditorDisplayFormatter.Shorten(step.PrimaryValue, 32)}",
        ScenarioStepType.CopyToClipboard => "Copy text to clipboard",
        ScenarioStepType.PasteClipboard => "Paste clipboard",
        ScenarioStepType.RunCommand => $"Run command: {EditorDisplayFormatter.Shorten(step.PrimaryValue, 28)}",
        ScenarioStepType.ActivateWindow => $"Focus window containing {EditorDisplayFormatter.Quote(EditorDisplayFormatter.Shorten(step.PrimaryValue, 18))}",
        ScenarioStepType.MouseClick => $"Mouse click ({EditorDisplayFormatter.NormalizeMouseButton(step.PrimaryValue)})",
        _ => EditorDisplayFormatter.BuildStepSummary(step)
    };

    private static string BuildPreviewStepHint(ScenarioStep step) => step.StepType switch
    {
        ScenarioStepType.LaunchProcess => "Launches the application and waits for its window before later typing steps continue.",
        ScenarioStepType.Delay => "Creates a small pause so the next action lands at the right moment.",
        ScenarioStepType.InsertText => "Fills in starter text that you can still edit after import.",
        ScenarioStepType.SendKeys => "Sends a keyboard shortcut into the focused app.",
        ScenarioStepType.OpenUrl => "Opens the link in your default browser.",
        ScenarioStepType.CopyToClipboard => "Places reusable text on your clipboard for later paste actions.",
        ScenarioStepType.PasteClipboard => "Pastes the clipboard into the focused app.",
        ScenarioStepType.RunCommand => "Runs a command or script step using the existing execution utilities.",
        ScenarioStepType.ActivateWindow => "Brings a matching application window to the front when possible.",
        ScenarioStepType.MouseClick => "Sends a simple mouse click event.",
        _ => "This becomes a normal scenario step after import."
    };

    private static string BuildTextActionTitle(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "Type starter text";
        if (value.Contains("Meeting notes", StringComparison.OrdinalIgnoreCase)) return "Type meeting note template";
        if (value.Contains("Research sprint", StringComparison.OrdinalIgnoreCase)) return "Type research checklist";
        if (value.Contains("Top priorities", StringComparison.OrdinalIgnoreCase)) return "Type priorities checklist";
        return value.Length > 28 || value.Contains('\n') ? "Type starter note" : $"Type {EditorDisplayFormatter.Quote(value.Trim())}";
    }

    private static string BuildShortcutDisplay(string shortcut) => shortcut switch
    {
        "^s" => "Ctrl+S",
        "^+v" => "Ctrl+Shift+V",
        "^v" => "Ctrl+V",
        "{ENTER}" => "Enter",
        _ when string.IsNullOrWhiteSpace(shortcut) => "shortcut",
        _ => shortcut
    };

    private static string BuildAppDisplayName(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return "app";
        return path.Trim().ToLowerInvariant() switch
        {
            "notepad.exe" => "Notepad",
            "cmd.exe" => "Command Prompt",
            _ => Path.GetFileNameWithoutExtension(path) is { Length: > 0 } fileName
                ? char.ToUpperInvariant(fileName[0]) + fileName[1..]
                : path
        };
    }

    private static Button CreateFilterChip(string text, bool isSelected)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlatStyle = FlatStyle.Flat,
            UseVisualStyleBackColor = false,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            Padding = new Padding(12, 5, 12, 5),
            Margin = new Padding(0, 0, 8, 8)
        };
        button.FlatAppearance.BorderSize = 0;
        ApplyChipStyle(button, isSelected);
        button.MouseEnter += (_, _) => { if (button.Tag as string != "selected") button.BackColor = Color.FromArgb(245, 247, 251); };
        button.MouseLeave += (_, _) => { if (button.Tag as string != "selected") button.BackColor = Color.FromArgb(248, 250, 253); };
        return button;
    }

    private static void ApplyChipStyle(Button button, bool isSelected)
    {
        button.Tag = isSelected ? "selected" : "idle";
        button.BackColor = isSelected ? UiTheme.AccentSoft : Color.FromArgb(248, 250, 253);
        button.ForeColor = isSelected ? UiTheme.Accent : UiTheme.TextSecondary;
    }

    private static Button CreatePrimaryButton(string text)
    {
        var button = new Button { Text = text, AutoSize = true, FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false, BackColor = UiTheme.Accent, ForeColor = Color.White, Font = new Font("Segoe UI", 9f, FontStyle.Bold), Padding = new Padding(14, 8, 14, 8), Margin = new Padding(0, 0, 10, 0) };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private static Button CreateSecondaryButton(string text)
    {
        var button = new Button { Text = text, AutoSize = true, FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false, BackColor = Color.FromArgb(245, 247, 251), ForeColor = UiTheme.TextPrimary, Font = new Font("Segoe UI", 9f, FontStyle.Regular), Padding = new Padding(12, 8, 12, 8), Margin = new Padding(0, 0, 10, 0) };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private static Button CreateGhostButton(string text)
    {
        var button = new Button { Text = text, AutoSize = true, FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false, BackColor = Color.Transparent, ForeColor = UiTheme.Accent, Font = new Font("Segoe UI", 8.75f, FontStyle.Bold), Padding = new Padding(8, 4, 8, 4), Margin = new Padding(0), Visible = false };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private static Control CreateTag(string text, string colorHex)
    {
        var accent = EditorDisplayFormatter.ParseColorHex(colorHex, UiTheme.Accent);
        return new Label { AutoSize = true, BackColor = Color.FromArgb(245, 247, 251), ForeColor = accent, Font = new Font("Segoe UI", 8.2f, FontStyle.Bold), Padding = new Padding(8, 4, 8, 4), Margin = new Padding(0, 0, 8, 8), Text = text };
    }

    private static Control CreateStepRow(int index, ScenarioStep step)
    {
        var card = new CardPanel { AutoSize = true, Width = 320, Padding = new Padding(14), Margin = new Padding(0, 0, 0, 10), BackColor = Color.FromArgb(249, 251, 254), BorderColor = Color.FromArgb(241, 244, 249) };
        var indexBadge = new Label { AutoSize = false, Width = 32, Height = 32, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), ForeColor = UiTheme.Accent, BackColor = UiTheme.AccentSoft, Text = index.ToString("00"), Margin = new Padding(0, 0, 12, 0) };
        var titleLabel = new Label { AutoSize = true, MaximumSize = new Size(240, 0), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), ForeColor = UiTheme.TextPrimary, Text = BuildPreviewStepTitle(step) };
        var hintLabel = new Label { AutoSize = true, MaximumSize = new Size(240, 0), Font = new Font("Segoe UI", 8.5f, FontStyle.Regular), ForeColor = UiTheme.TextSecondary, Margin = new Padding(0, 6, 0, 0), Text = BuildPreviewStepHint(step) };
        var textFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        textFlow.Controls.Add(titleLabel);
        textFlow.Controls.Add(hintLabel);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, AutoSize = true };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 44f));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        layout.Controls.Add(indexBadge, 0, 0);
        layout.Controls.Add(textFlow, 1, 0);
        card.Controls.Add(layout);
        return card;
    }
}

public sealed class TemplateScenarioRequestedEventArgs : EventArgs
{
    public required string TemplateName { get; init; }

    public required ScenarioDefinition Scenario { get; init; }
}
