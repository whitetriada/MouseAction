using System.ComponentModel;
using MouseAction.Models;

namespace MouseAction.Forms.Controls;

public sealed class MenuSegmentCardControl : UserControl
{
    private readonly CardPanel _card = new() { Dock = DockStyle.Fill, Padding = new Padding(14), CornerRadius = 12 };
    private readonly Panel _colorSwatch = new() { Width = 14, Height = 14, Margin = new Padding(0, 2, 8, 0) };
    private readonly Label _indexLabel = new();
    private readonly Label _titleLabel = new();
    private readonly Label _summaryLabel = new();
    private readonly Label _glyphLabel = new();
    private readonly Button _duplicateButton = CreateSmallButton("Duplicate");
    private readonly Button _deleteButton = CreateSmallButton("Delete");
    private readonly Button _moveUpButton = CreateSmallButton("Up");
    private readonly Button _moveDownButton = CreateSmallButton("Down");
    private MenuItemDefinition? _item;
    private bool _selected;
    private bool _canMoveUp;
    private bool _canMoveDown;

    public event EventHandler? SegmentSelected;
    public event EventHandler? DuplicateRequested;
    public event EventHandler? DeleteRequested;
    public event EventHandler? MoveUpRequested;
    public event EventHandler? MoveDownRequested;

    public MenuSegmentCardControl()
    {
        Height = 116;
        Margin = new Padding(0, 0, 0, 12);
        BackColor = Color.Transparent;

        _glyphLabel.TextAlign = ContentAlignment.MiddleCenter;
        _glyphLabel.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
        _glyphLabel.ForeColor = UiTheme.Accent;
        _glyphLabel.BackColor = UiTheme.AccentSoft;
        _glyphLabel.Size = new Size(46, 46);
        _glyphLabel.Margin = new Padding(0);

        _indexLabel.AutoSize = true;
        _indexLabel.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        _indexLabel.ForeColor = UiTheme.TextSecondary;
        _indexLabel.Dock = DockStyle.Top;

        _titleLabel.AutoSize = true;
        _titleLabel.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        _titleLabel.ForeColor = UiTheme.TextPrimary;
        _titleLabel.Dock = DockStyle.Top;

        _summaryLabel.AutoSize = true;
        _summaryLabel.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
        _summaryLabel.ForeColor = UiTheme.TextSecondary;
        _summaryLabel.Dock = DockStyle.Top;
        _summaryLabel.Padding = new Padding(0, 6, 0, 0);

        _duplicateButton.Click += (_, _) => DuplicateRequested?.Invoke(this, EventArgs.Empty);
        _deleteButton.Click += (_, _) => DeleteRequested?.Invoke(this, EventArgs.Empty);
        _moveUpButton.Click += (_, _) => MoveUpRequested?.Invoke(this, EventArgs.Empty);
        _moveDownButton.Click += (_, _) => MoveDownRequested?.Invoke(this, EventArgs.Empty);

        var buttonFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 34,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0),
            Padding = new Padding(0, 8, 0, 0)
        };
        buttonFlow.Controls.Add(_duplicateButton);
        buttonFlow.Controls.Add(_deleteButton);
        buttonFlow.Controls.Add(_moveUpButton);
        buttonFlow.Controls.Add(_moveDownButton);

        var titleFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        titleFlow.Controls.Add(_colorSwatch);
        titleFlow.Controls.Add(_titleLabel);

        var textPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 0, 0, 0) };
        textPanel.Controls.Add(buttonFlow);
        textPanel.Controls.Add(_summaryLabel);
        textPanel.Controls.Add(titleFlow);
        textPanel.Controls.Add(_indexLabel);

        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2
        };
        mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 56f));
        mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        mainLayout.Controls.Add(_glyphLabel, 0, 0);
        mainLayout.Controls.Add(textPanel, 1, 0);

        _card.Controls.Add(mainLayout);
        Controls.Add(_card);

        WireSelection(_card);
        ApplySelectedState();
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public MenuItemDefinition? Item
    {
        get => _item;
        set
        {
            _item = value;
            RefreshDisplay();
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SegmentIndex { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string SummaryText { get; set; } = string.Empty;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Selected
    {
        get => _selected;
        set
        {
            if (_selected == value)
            {
                return;
            }

            _selected = value;
            ApplySelectedState();
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool CanMoveUp
    {
        get => _canMoveUp;
        set
        {
            if (_canMoveUp == value)
            {
                return;
            }

            _canMoveUp = value;
            ApplyMoveState();
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool CanMoveDown
    {
        get => _canMoveDown;
        set
        {
            if (_canMoveDown == value)
            {
                return;
            }

            _canMoveDown = value;
            ApplyMoveState();
        }
    }

    private void RefreshDisplay()
    {
        if (_item is null)
        {
            _indexLabel.Text = string.Empty;
            _titleLabel.Text = string.Empty;
            _summaryLabel.Text = string.Empty;
            _glyphLabel.Text = string.Empty;
            _colorSwatch.BackColor = UiTheme.Border;
            return;
        }

        _indexLabel.Text = $"SEGMENT {SegmentIndex:00}";
        _titleLabel.Text = string.IsNullOrWhiteSpace(_item.Title) ? "Untitled segment" : _item.Title;
        _summaryLabel.Text = SummaryText;
        _glyphLabel.Text = EditorDisplayFormatter.GetActionGlyph(_item.ActionType);
        _glyphLabel.ForeColor = _item.IsEnabled ? UiTheme.Accent : UiTheme.TextSecondary;
        _glyphLabel.BackColor = _item.IsEnabled ? UiTheme.AccentSoft : UiTheme.SurfaceMuted;
        _colorSwatch.BackColor = EditorDisplayFormatter.ParseColorHex(_item.ColorHex, UiTheme.Accent);
    }

    private void ApplySelectedState()
    {
        _card.BorderColor = _selected ? UiTheme.Accent : UiTheme.Border;
        _card.BackColor = _selected ? Color.FromArgb(248, 251, 255) : UiTheme.Surface;
        ApplyMoveState();
        Invalidate(true);
    }

    private void ApplyMoveState()
    {
        _moveUpButton.Enabled = _canMoveUp;
        _moveDownButton.Enabled = _canMoveDown;
    }

    private void WireSelection(Control root)
    {
        if (root is not Button)
        {
            root.Click += (_, _) => SegmentSelected?.Invoke(this, EventArgs.Empty);
        }

        foreach (Control child in root.Controls)
        {
            WireSelection(child);
        }
    }

    private static Button CreateSmallButton(string text)
    {
        return new Button
        {
            Text = text,
            AutoSize = true,
            FlatStyle = FlatStyle.Flat,
            UseVisualStyleBackColor = false,
            BackColor = UiTheme.SurfaceMuted,
            ForeColor = UiTheme.TextPrimary,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
            Padding = new Padding(10, 4, 10, 4),
            Margin = new Padding(0, 0, 8, 0)
        };
    }
}
