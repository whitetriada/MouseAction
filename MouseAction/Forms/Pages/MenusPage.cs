using MouseAction.Forms.Controls;
using MouseAction.Models;

namespace MouseAction.Forms.Pages;

public sealed class MenusPage : EditorPageBase
{
    private readonly TextBox _searchTextBox = new();
    private readonly ListBox _menuList = new();
    private readonly Panel _menuLibraryHost = new() { Dock = DockStyle.Fill, BackColor = Color.Transparent };
    private readonly Panel _emptyLibraryPanel = new() { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };
    private readonly TextBox _menuNameTextBox = new();
    private readonly CheckBox _menuEnabledCheckBox = new() { Text = "Menu enabled", AutoSize = true };
    private readonly CheckBox _defaultMenuCheckBox = new() { Text = "Use as default wheel", AutoSize = true };
    private readonly Label _menuMetaLabel = new();
    private readonly WheelPreviewControl _wheelPreview = new() { Dock = DockStyle.Fill, Margin = new Padding(0) };
    private readonly Label _previewHintLabel = new();
    private readonly FlowLayoutPanel _segmentFlow = new();
    private readonly MenuItemEditorControl _segmentEditor = new();
    private readonly Button _newMenuButton = CreatePrimaryButton("New Menu");
    private readonly Button _duplicateMenuButton = CreateSecondaryButton("Duplicate");
    private readonly Button _deleteMenuButton = CreateSecondaryButton("Delete");
    private readonly Button _addSegmentButton = CreatePrimaryButton("Add Segment");
    private AppConfiguration? _configuration;
    private List<MenuDefinition> _filteredMenus = [];
    private int _selectedSegmentIndex = -1;
    private bool _bindingMenuFields;

    public override string PageTitle => "Menus";

    public override string PageSubtitle => "Menus are where segments actually run your scenarios and actions.";

    public event EventHandler? NewScenarioRequested;

    public MenusPage()
    {
        BackColor = UiTheme.AppBackground;
        Dock = DockStyle.Fill;

        InitializeLibrary();
        InitializeMenuDetails();
        InitializePreviewAndSegments();

        _wheelPreview.SegmentSelected += (_, segmentIndex) => SelectSegment(segmentIndex);
        _wheelPreview.EmptyAreaClicked += (_, _) =>
        {
            if (SelectedMenu is not null && SelectedMenu.Items.Count == 0)
            {
                AddSegment();
            }
        };

        _segmentEditor.ItemChanged += (_, message) =>
        {
            RefreshSelectedMenuVisuals();
            NotifyContentChanged(message);
        };
        _segmentEditor.DuplicateRequested += (_, _) => DuplicateSegment(_selectedSegmentIndex);
        _segmentEditor.DeleteRequested += (_, _) => DeleteSegment(_selectedSegmentIndex);
        _segmentEditor.MoveUpRequested += (_, _) => MoveSegment(_selectedSegmentIndex, -1);
        _segmentEditor.MoveDownRequested += (_, _) => MoveSegment(_selectedSegmentIndex, 1);
        _segmentEditor.NewScenarioRequested += (_, _) => NewScenarioRequested?.Invoke(this, EventArgs.Empty);

        Controls.Add(BuildLayout());
    }

    public override void BindData(AppConfiguration configuration, string configPath)
    {
        _configuration = configuration;
        RefreshMenuLibrary(SelectedMenu?.Id ?? configuration.DefaultMenuId);
    }

    public void AssignScenarioToSelectedSegment(string scenarioId)
    {
        if (SelectedItem is null)
        {
            return;
        }

        SelectedItem.ActionType = MenuItemActionType.RunScenario;
        SelectedItem.ScenarioId = scenarioId;
        if (string.IsNullOrWhiteSpace(SelectedItem.Title) || SelectedItem.Title.StartsWith("Segment ", StringComparison.OrdinalIgnoreCase))
        {
            SelectedItem.Title = ResolveScenario(scenarioId)?.Name ?? "Run scenario";
        }
        RefreshSelectedMenuVisuals();
        NotifyContentChanged("Selected segment now runs the new scenario.");
    }

    private MenuDefinition? SelectedMenu => _menuList.SelectedItem as MenuDefinition;

    private MenuItemDefinition? SelectedItem => SelectedMenu is not null
        && _selectedSegmentIndex >= 0
        && _selectedSegmentIndex < SelectedMenu.Items.Count
            ? SelectedMenu.Items[_selectedSegmentIndex]
            : null;

    private void InitializeLibrary()
    {
        _searchTextBox.Dock = DockStyle.Top;
        _searchTextBox.PlaceholderText = "Search menus";
        _searchTextBox.Margin = new Padding(0, 0, 0, 12);
        _searchTextBox.TextChanged += (_, _) => RefreshMenuLibrary(SelectedMenu?.Id);

        _menuList.BorderStyle = BorderStyle.None;
        _menuList.Dock = DockStyle.Fill;
        _menuList.Font = new Font("Segoe UI", 10f, FontStyle.Regular);
        _menuList.BackColor = UiTheme.Surface;
        _menuList.ForeColor = UiTheme.TextPrimary;
        _menuList.DrawMode = DrawMode.OwnerDrawFixed;
        _menuList.ItemHeight = 64;
        _menuList.IntegralHeight = false;
        _menuList.DrawItem += MenuList_DrawItem;
        _menuList.SelectedIndexChanged += (_, _) => HandleMenuSelectionChanged();

        _newMenuButton.Click += (_, _) => CreateMenu();
        _duplicateMenuButton.Click += (_, _) => DuplicateMenu();
        _deleteMenuButton.Click += (_, _) => DeleteMenu();

        _menuLibraryHost.Controls.Add(_menuList);

        var emptyTitle = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 11f, FontStyle.Bold),
            ForeColor = UiTheme.TextPrimary,
            Text = "No menus yet"
        };
        var emptyText = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(220, 0),
            Font = new Font("Segoe UI", 9f, FontStyle.Regular),
            ForeColor = UiTheme.TextSecondary,
            Text = "Create your first wheel menu and start adding segments that launch apps, text, shortcuts, or scenarios."
        };
        var emptyLayout = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(18)
        };
        emptyLayout.Controls.Add(emptyTitle);
        emptyLayout.Controls.Add(emptyText);
        emptyLayout.Controls.Add(CreateInsetButton("Create first menu", (_, _) => CreateMenu()));
        _emptyLibraryPanel.Controls.Add(emptyLayout);
    }

    private void InitializeMenuDetails()
    {
        _menuNameTextBox.Dock = DockStyle.Top;
        _menuNameTextBox.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
        _menuNameTextBox.TextChanged += (_, _) =>
        {
            if (_bindingMenuFields || SelectedMenu is null)
            {
                return;
            }

            SelectedMenu.Name = _menuNameTextBox.Text;
            RefreshMenuLibrary(SelectedMenu.Id);
            NotifyContentChanged("Menu renamed.");
        };

        _menuEnabledCheckBox.CheckedChanged += (_, _) =>
        {
            if (_bindingMenuFields || SelectedMenu is null)
            {
                return;
            }

            SelectedMenu.IsEnabled = _menuEnabledCheckBox.Checked;
            RefreshSelectedMenuVisuals();
            NotifyContentChanged("Menu state updated.");
        };

        _defaultMenuCheckBox.CheckedChanged += (_, _) =>
        {
            if (_bindingMenuFields || _configuration is null || SelectedMenu is null)
            {
                return;
            }

            if (_defaultMenuCheckBox.Checked)
            {
                _configuration.DefaultMenuId = SelectedMenu.Id;
            }
            else if (_configuration.DefaultMenuId == SelectedMenu.Id)
            {
                _configuration.DefaultMenuId = _configuration.Menus.FirstOrDefault(menu => menu.Id != SelectedMenu.Id)?.Id ?? SelectedMenu.Id;
            }

            RefreshMenuLibrary(SelectedMenu.Id);
            NotifyContentChanged("Default menu updated.");
        };

        _menuMetaLabel.AutoSize = true;
        _menuMetaLabel.Dock = DockStyle.Top;
        _menuMetaLabel.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
        _menuMetaLabel.ForeColor = UiTheme.TextSecondary;
        _menuMetaLabel.Padding = new Padding(0, 8, 0, 0);

        _duplicateMenuButton.Enabled = false;
        _deleteMenuButton.Enabled = false;
    }

    private void InitializePreviewAndSegments()
    {
        _previewHintLabel.AutoSize = true;
        _previewHintLabel.Dock = DockStyle.Bottom;
        _previewHintLabel.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
        _previewHintLabel.ForeColor = UiTheme.TextSecondary;
        _previewHintLabel.Padding = new Padding(0, 12, 0, 0);

        _segmentFlow.Dock = DockStyle.Fill;
        _segmentFlow.FlowDirection = FlowDirection.TopDown;
        _segmentFlow.WrapContents = false;
        _segmentFlow.AutoScroll = true;
        _segmentFlow.Padding = new Padding(0);
        _segmentFlow.Resize += (_, _) => ResizeSegmentCards();

        _addSegmentButton.Click += (_, _) => AddSegment();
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
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 356f));

        root.Controls.Add(BuildLibraryColumn(), 0, 0);
        root.Controls.Add(BuildCenterColumn(), 1, 0);
        root.Controls.Add(BuildDetailsColumn(), 2, 0);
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
        buttonFlow.Controls.Add(_newMenuButton);

        card.Controls.Add(_emptyLibraryPanel);
        card.Controls.Add(_menuLibraryHost);
        card.Controls.Add(buttonFlow);
        card.Controls.Add(_searchTextBox);
        card.Controls.Add(new SectionHeader
        {
            Title = "Menu Library",
            Subtitle = "Pick the wheel you want to edit and decide which scenarios or actions each segment should run."
        });

        return card;
    }

    private Control BuildCenterColumn()
    {
        var shell = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 430f));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var previewCard = new CardPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18),
            Margin = new Padding(0, 0, 0, 16)
        };
        previewCard.Controls.Add(_previewHintLabel);
        previewCard.Controls.Add(_wheelPreview);
        previewCard.Controls.Add(new SectionHeader
        {
            Title = "Wheel Preview",
            Subtitle = "Click a segment in the wheel to select it. Each slice represents a scenario or action the menu can trigger."
        });

        var segmentCard = new CardPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18)
        };
        segmentCard.Controls.Add(_segmentFlow);
        segmentCard.Controls.Add(BuildSegmentToolbar());
        segmentCard.Controls.Add(new SectionHeader
        {
            Title = "Segments",
            Subtitle = "See the wheel as a readable list so each segment's meaning stays obvious."
        });

        shell.Controls.Add(previewCard, 0, 0);
        shell.Controls.Add(segmentCard, 0, 1);
        return shell;
    }

    private Control BuildDetailsColumn()
    {
        var shell = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };
        shell.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var menuCard = new CardPanel
        {
            Dock = DockStyle.Top,
            Padding = new Padding(18),
            Margin = new Padding(0, 0, 0, 16)
        };

        var buttonFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 38,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 12, 0, 0)
        };
        buttonFlow.Controls.Add(_duplicateMenuButton);
        buttonFlow.Controls.Add(_deleteMenuButton);

        var detailsFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false
        };
        detailsFlow.Controls.Add(CreateFieldLabel("Menu name"));
        detailsFlow.Controls.Add(_menuNameTextBox);
        detailsFlow.Controls.Add(CreateSpacer(8));
        detailsFlow.Controls.Add(_menuEnabledCheckBox);
        detailsFlow.Controls.Add(_defaultMenuCheckBox);
        detailsFlow.Controls.Add(_menuMetaLabel);

        menuCard.Controls.Add(buttonFlow);
        menuCard.Controls.Add(detailsFlow);
        menuCard.Controls.Add(new SectionHeader
        {
            Title = "Menu Details",
            Subtitle = "Rename the wheel, toggle it on or off, and decide whether this is the default menu the hotkey opens."
        });

        shell.Controls.Add(menuCard, 0, 0);
        shell.Controls.Add(_segmentEditor, 0, 1);
        return shell;
    }

    private void RefreshMenuLibrary(string? selectedMenuId)
    {
        if (_configuration is null)
        {
            return;
        }

        var query = _searchTextBox.Text.Trim();
        _filteredMenus = _configuration.Menus
            .Where(menu =>
                string.IsNullOrWhiteSpace(query)
                || menu.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
                || menu.Items.Any(item =>
                    item.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
                    || EditorDisplayFormatter.BuildMenuItemSummary(item, ResolveScenario).Contains(query, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        _menuList.DataSource = null;
        _menuList.DisplayMember = nameof(MenuDefinition.Name);
        _menuList.DataSource = _filteredMenus;

        _emptyLibraryPanel.Visible = _configuration.Menus.Count == 0;
        _menuLibraryHost.Visible = !_emptyLibraryPanel.Visible;

        SelectMenuById(selectedMenuId);
        HandleMenuSelectionChanged();
    }

    private void HandleMenuSelectionChanged()
    {
        var menu = SelectedMenu;
        _selectedSegmentIndex = menu?.Items.Count > 0
            ? Math.Min(_selectedSegmentIndex < 0 ? 0 : _selectedSegmentIndex, menu.Items.Count - 1)
            : -1;

        BindMenuHeader();
        RefreshSelectedMenuVisuals();
    }

    private void BindMenuHeader()
    {
        _bindingMenuFields = true;

        try
        {
            var menu = SelectedMenu;
            var hasMenu = menu is not null;

            _menuNameTextBox.Enabled = hasMenu;
            _menuEnabledCheckBox.Enabled = hasMenu;
            _defaultMenuCheckBox.Enabled = hasMenu;
            _duplicateMenuButton.Enabled = hasMenu;
            _deleteMenuButton.Enabled = hasMenu;
            _addSegmentButton.Enabled = hasMenu;

            _menuNameTextBox.Text = menu?.Name ?? string.Empty;
            _menuEnabledCheckBox.Checked = menu?.IsEnabled ?? false;
            _defaultMenuCheckBox.Checked = hasMenu && _configuration?.DefaultMenuId == menu!.Id;
            _menuMetaLabel.Text = menu is null
                ? string.Empty
                : $"{menu.Items.Count} segment{(menu.Items.Count == 1 ? string.Empty : "s")} | {(menu.IsEnabled ? "Enabled" : "Disabled")}";
        }
        finally
        {
            _bindingMenuFields = false;
        }
    }

    private void RefreshSelectedMenuVisuals()
    {
        var menu = SelectedMenu;

        _wheelPreview.Menu = menu;
        _wheelPreview.SelectedIndex = _selectedSegmentIndex;
        _previewHintLabel.Text = menu is null
            ? "Choose or create a menu to preview its wheel."
            : menu.Items.Count == 0
                ? "This wheel has no segments yet. Add one, then choose whether it should run a scenario or another action."
                : "Click any segment in the wheel or list to focus its editor and see what it will run.";

        RebuildSegmentCards();
        _segmentEditor.BindItem(SelectedItem, _configuration?.Scenarios ?? [], _selectedSegmentIndex, menu?.Items.Count ?? 0);
    }

    private void RebuildSegmentCards()
    {
        _segmentFlow.Controls.Clear();

        var menu = SelectedMenu;
        if (menu is null)
        {
            _segmentFlow.Controls.Add(CreateSegmentEmptyState(
                "No menu selected",
                "Choose a menu from the left or create a new one to start adding wheel segments.",
                "Create menu",
                (_, _) => CreateMenu()));
            ResizeSegmentCards();
            return;
        }

        if (menu.Items.Count == 0)
        {
            _segmentFlow.Controls.Add(CreateSegmentEmptyState(
                "No segments yet",
                "Add your first segment and decide whether it should launch an app, type text, open a site, or run a scenario from My Scenarios.",
                "Add first segment",
                (_, _) => AddSegment()));
        }
        else
        {
            for (var index = 0; index < menu.Items.Count; index++)
            {
                var segmentIndex = index;
                var item = menu.Items[index];
                var card = new MenuSegmentCardControl
                {
                    SegmentIndex = index + 1,
                    Item = item,
                    SummaryText = EditorDisplayFormatter.BuildMenuItemSummary(item, ResolveScenario),
                    Selected = index == _selectedSegmentIndex,
                    CanMoveUp = index > 0,
                    CanMoveDown = index < menu.Items.Count - 1
                };
                card.SegmentSelected += (_, _) => SelectSegment(segmentIndex);
                card.DuplicateRequested += (_, _) => DuplicateSegment(segmentIndex);
                card.DeleteRequested += (_, _) => DeleteSegment(segmentIndex);
                card.MoveUpRequested += (_, _) => MoveSegment(segmentIndex, -1);
                card.MoveDownRequested += (_, _) => MoveSegment(segmentIndex, 1);
                _segmentFlow.Controls.Add(card);
            }
        }

        ResizeSegmentCards();
    }

    private void SelectSegment(int index)
    {
        _selectedSegmentIndex = index;
        RefreshSelectedMenuVisuals();
    }

    private void CreateMenu()
    {
        if (_configuration is null)
        {
            return;
        }

        var menu = new MenuDefinition
        {
            Name = BuildUniqueMenuName($"Menu {_configuration.Menus.Count + 1}")
        };

        _configuration.Menus.Add(menu);
        if (string.IsNullOrWhiteSpace(_configuration.DefaultMenuId))
        {
            _configuration.DefaultMenuId = menu.Id;
        }

        RefreshMenuLibrary(menu.Id);
        NotifyContentChanged("Menu created.");
    }

    private void DuplicateMenu()
    {
        if (_configuration is null || SelectedMenu is null)
        {
            return;
        }

        var clone = SelectedMenu.CloneWithNewId();
        clone.Name = BuildUniqueMenuName(clone.Name);
        _configuration.Menus.Add(clone);
        RefreshMenuLibrary(clone.Id);
        NotifyContentChanged("Menu duplicated.");
    }

    private void DeleteMenu()
    {
        if (_configuration is null || SelectedMenu is null)
        {
            return;
        }

        var menu = SelectedMenu;
        if (_configuration.Menus.Count == 1)
        {
            MessageBox.Show(
                "MouseAction needs at least one menu so the wheel still has something to open. Create another menu first if you want to replace this one.",
                "MouseAction",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        if (MessageBox.Show(
            $"Delete menu '{menu.Name}'?",
            "MouseAction",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        _configuration.Menus.Remove(menu);
        if (_configuration.DefaultMenuId == menu.Id)
        {
            _configuration.DefaultMenuId = _configuration.Menus.FirstOrDefault()?.Id ?? string.Empty;
        }

        RefreshMenuLibrary(_configuration.Menus.FirstOrDefault()?.Id);
        NotifyContentChanged("Menu deleted.");
    }

    private void AddSegment()
    {
        var menu = SelectedMenu;
        if (menu is null)
        {
            return;
        }

        var item = CreateDefaultSegment(menu.Items.Count);
        menu.Items.Add(item);
        _selectedSegmentIndex = menu.Items.Count - 1;
        RefreshSelectedMenuVisuals();
        NotifyContentChanged("Segment added.");
    }

    private void DuplicateSegment(int segmentIndex)
    {
        var menu = SelectedMenu;
        if (menu is null || segmentIndex < 0 || segmentIndex >= menu.Items.Count)
        {
            return;
        }

        var clone = menu.Items[segmentIndex].CloneWithNewId();
        menu.Items.Insert(segmentIndex + 1, clone);
        _selectedSegmentIndex = segmentIndex + 1;
        RefreshSelectedMenuVisuals();
        NotifyContentChanged("Segment duplicated.");
    }

    private void DeleteSegment(int segmentIndex)
    {
        var menu = SelectedMenu;
        if (menu is null || segmentIndex < 0 || segmentIndex >= menu.Items.Count)
        {
            return;
        }

        if (MessageBox.Show(
            $"Delete segment {segmentIndex + 1}?",
            "MouseAction",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        menu.Items.RemoveAt(segmentIndex);
        _selectedSegmentIndex = menu.Items.Count == 0 ? -1 : Math.Min(segmentIndex, menu.Items.Count - 1);
        RefreshSelectedMenuVisuals();
        NotifyContentChanged("Segment deleted.");
    }

    private void MoveSegment(int segmentIndex, int delta)
    {
        var menu = SelectedMenu;
        if (menu is null)
        {
            return;
        }

        var targetIndex = segmentIndex + delta;
        if (segmentIndex < 0 || targetIndex < 0 || segmentIndex >= menu.Items.Count || targetIndex >= menu.Items.Count)
        {
            return;
        }

        var item = menu.Items[segmentIndex];
        menu.Items.RemoveAt(segmentIndex);
        menu.Items.Insert(targetIndex, item);
        _selectedSegmentIndex = targetIndex;
        RefreshSelectedMenuVisuals();
        NotifyContentChanged("Segment order updated.");
    }

    private void SelectMenuById(string? menuId)
    {
        if (_menuList.Items.Count == 0)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(menuId))
        {
            for (var index = 0; index < _menuList.Items.Count; index++)
            {
                if (_menuList.Items[index] is MenuDefinition menu && menu.Id == menuId)
                {
                    _menuList.SelectedIndex = index;
                    return;
                }
            }
        }

        _menuList.SelectedIndex = 0;
    }

    private void MenuList_DrawItem(object? sender, DrawItemEventArgs e)
    {
        e.DrawBackground();

        if (e.Index < 0 || e.Index >= _menuList.Items.Count)
        {
            return;
        }

        var menu = (MenuDefinition)_menuList.Items[e.Index];
        var isSelected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        var background = isSelected ? UiTheme.AccentSoft : UiTheme.Surface;
        var textColor = isSelected ? UiTheme.Accent : UiTheme.TextPrimary;

        using var backgroundBrush = new SolidBrush(background);
        using var titleBrush = new SolidBrush(textColor);
        using var metaBrush = new SolidBrush(UiTheme.TextSecondary);
        using var badgeBrush = new SolidBrush(_configuration?.DefaultMenuId == menu.Id ? UiTheme.AccentSoft : UiTheme.SurfaceMuted);
        using var badgeTextBrush = new SolidBrush(_configuration?.DefaultMenuId == menu.Id ? UiTheme.Accent : UiTheme.TextSecondary);
        using var titleFont = new Font("Segoe UI", 10f, FontStyle.Bold);
        using var metaFont = new Font("Segoe UI", 8.7f, FontStyle.Regular);
        using var badgeFont = new Font("Segoe UI", 7.8f, FontStyle.Bold);

        var bounds = Rectangle.Inflate(e.Bounds, -4, -4);
        e.Graphics.FillRectangle(backgroundBrush, bounds);

        var title = string.IsNullOrWhiteSpace(menu.Name) ? "Untitled menu" : menu.Name;
        var meta = $"{menu.Items.Count} segment{(menu.Items.Count == 1 ? string.Empty : "s")} | {(menu.IsEnabled ? "Enabled" : "Disabled")}";

        e.Graphics.DrawString(title, titleFont, titleBrush, bounds.Left + 10, bounds.Top + 8);
        e.Graphics.DrawString(meta, metaFont, metaBrush, bounds.Left + 10, bounds.Top + 30);

        if (_configuration?.DefaultMenuId == menu.Id)
        {
            var badgeRect = new Rectangle(bounds.Right - 72, bounds.Top + 14, 60, 22);
            e.Graphics.FillRectangle(badgeBrush, badgeRect);
            e.Graphics.DrawString("DEFAULT", badgeFont, badgeTextBrush, badgeRect, new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            });
        }
    }

    private ScenarioDefinition? ResolveScenario(string scenarioId)
    {
        return _configuration?.Scenarios.FirstOrDefault(scenario => scenario.Id == scenarioId);
    }

    private Control CreateSegmentEmptyState(string title, string description, string buttonText, EventHandler onClick)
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

    private Control BuildSegmentToolbar()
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
            Text = "Use the list for structure and the wheel preview for quick selection."
        };

        toolbar.Controls.Add(hintLabel, 0, 0);
        toolbar.Controls.Add(_addSegmentButton, 1, 0);
        return toolbar;
    }

    private void ResizeSegmentCards()
    {
        var targetWidth = Math.Max(340, _segmentFlow.ClientSize.Width - 26);

        foreach (Control control in _segmentFlow.Controls)
        {
            control.Width = targetWidth;
        }
    }

    private static MenuItemDefinition CreateDefaultSegment(int existingCount)
    {
        var palette = new[]
        {
            "#4F8EF7",
            "#4CAF50",
            "#FB8C00",
            "#E85D75",
            "#7E57C2",
            "#546E7A"
        };

        return new MenuItemDefinition
        {
            Title = $"Segment {existingCount + 1}",
            ColorHex = palette[existingCount % palette.Length],
            ActionType = MenuItemActionType.InsertText,
            PrimaryValue = "Hello from MouseAction"
        };
    }

    private string BuildUniqueMenuName(string baseName)
    {
        if (_configuration is null)
        {
            return baseName;
        }

        var existingNames = _configuration.Menus
            .Select(menu => menu.Name)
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
