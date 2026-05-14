using System.ComponentModel;
using MouseAction.Forms.Templates;

namespace MouseAction.Forms.Controls;

public sealed class ScenarioTemplateCardControl : UserControl
{
    private readonly CardPanel _card = new() { Dock = DockStyle.Fill, Padding = new Padding(18), CornerRadius = 16, BackColor = Color.WhiteSmoke };
    private readonly FlowLayoutPanel _topBadgeFlow = new() { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Margin = new Padding(0) };
    private readonly Label _titleLabel = new();
    private readonly Label _descriptionLabel = new();
    private readonly Label _metaLabel = new();
    private readonly Label _glyphLabel = new();
    private readonly FlowLayoutPanel _tagFlow = new() { Dock = DockStyle.Top, AutoSize = true, WrapContents = true, Margin = new Padding(0, 10, 0, 0) };
    private readonly Button _useTemplateButton = CreateActionButton("Use Template", true);
    private readonly Button _previewButton = CreateActionButton("Preview", false);
    private readonly Label _categoryBadgeLabel = CreateBadgeLabel();
    private readonly Label _usageBadgeLabel = CreateBadgeLabel();
    private ScenarioTemplateSeed? _template;
    private bool _selected;
    private int _appliedCount;

    public event EventHandler? TemplateSelected;
    public event EventHandler? UseTemplateRequested;

    public ScenarioTemplateCardControl()
    {
        Height = 236;
        Width = 316;
        Margin = new Padding(0, 0, 18, 18);
        BackColor = Color.Transparent;

        _glyphLabel.TextAlign = ContentAlignment.MiddleCenter;
        _glyphLabel.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
        _glyphLabel.ForeColor = Color.White;
        _glyphLabel.Size = new Size(40, 40);
        _glyphLabel.Margin = new Padding(0, 0, 10, 0);

        _titleLabel.AutoSize = true;
        _titleLabel.Font = new Font("Segoe UI", 12.25f, FontStyle.Bold);
        _titleLabel.ForeColor = UiTheme.TextPrimary;
        _titleLabel.Dock = DockStyle.Top;

        _descriptionLabel.AutoSize = true;
        _descriptionLabel.MaximumSize = new Size(250, 0);
        _descriptionLabel.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
        _descriptionLabel.ForeColor = UiTheme.TextSecondary;
        _descriptionLabel.Dock = DockStyle.Top;
        _descriptionLabel.Padding = new Padding(0, 10, 0, 0);

        _metaLabel.AutoSize = true;
        _metaLabel.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
        _metaLabel.ForeColor = UiTheme.TextSecondary;
        _metaLabel.Dock = DockStyle.Top;
        _metaLabel.Padding = new Padding(0, 10, 0, 0);

        _useTemplateButton.Click += (_, _) => UseTemplateRequested?.Invoke(this, EventArgs.Empty);
        _previewButton.Click += (_, _) => TemplateSelected?.Invoke(this, EventArgs.Empty);

        var buttonFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 40,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0, 8, 0, 0)
        };
        buttonFlow.Controls.Add(_useTemplateButton);
        buttonFlow.Controls.Add(_previewButton);

        _topBadgeFlow.Controls.Add(_glyphLabel);
        _topBadgeFlow.Controls.Add(_categoryBadgeLabel);
        _topBadgeFlow.Controls.Add(_usageBadgeLabel);

        var contentFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = false,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        contentFlow.Controls.Add(_topBadgeFlow);
        contentFlow.Controls.Add(_titleLabel);
        contentFlow.Controls.Add(_descriptionLabel);
        contentFlow.Controls.Add(_metaLabel);
        contentFlow.Controls.Add(_tagFlow);

        _card.Controls.Add(buttonFlow);
        _card.Controls.Add(contentFlow);
        Controls.Add(_card);

        WireSelection(_card);
        WireHoverState(this);
        ApplySelectedState();
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal ScenarioTemplateSeed? Template
    {
        get => _template;
        set
        {
            _template = value;
            RefreshDisplay();
        }
    }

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
    public int AppliedCount
    {
        get => _appliedCount;
        set
        {
            _appliedCount = value;
            RefreshDisplay();
        }
    }

    private void RefreshDisplay()
    {
        _tagFlow.Controls.Clear();

        if (_template is null)
        {
            _titleLabel.Text = string.Empty;
            _descriptionLabel.Text = string.Empty;
            _metaLabel.Text = string.Empty;
            _glyphLabel.Text = string.Empty;
            _glyphLabel.BackColor = UiTheme.Accent;
            _categoryBadgeLabel.Visible = false;
            _usageBadgeLabel.Visible = false;
            return;
        }

        var accent = EditorDisplayFormatter.ParseColorHex(_template.AccentColorHex, UiTheme.Accent);
        _glyphLabel.Text = BuildGlyph(_template);
        _glyphLabel.BackColor = accent;
        _categoryBadgeLabel.Text = _template.Category;
        _categoryBadgeLabel.BackColor = Color.FromArgb(242, 245, 250);
        _categoryBadgeLabel.ForeColor = UiTheme.TextPrimary;
        _categoryBadgeLabel.Visible = true;
        _usageBadgeLabel.Visible = _appliedCount > 0;
        _usageBadgeLabel.Text = _appliedCount > 0
            ? $"Added {_appliedCount}x"
            : string.Empty;
        _usageBadgeLabel.BackColor = Color.FromArgb(236, 242, 255);
        _usageBadgeLabel.ForeColor = accent;
        _titleLabel.Text = _template.Name;
        _descriptionLabel.Text = _template.Description;
        _metaLabel.Text = $"{_template.Steps.Count} step{(_template.Steps.Count == 1 ? string.Empty : "s")} | Ready to import" +
            (_appliedCount > 0 ? " | Creates another editable copy" : string.Empty);

        foreach (var tag in _template.Tags.Take(3))
        {
            _tagFlow.Controls.Add(CreateTag(tag, accent));
        }
    }

    private void ApplySelectedState()
    {
        _card.BorderColor = _selected ? UiTheme.Accent : UiTheme.Border;
        _card.BackColor = _selected ? Color.FromArgb(248, 251, 255) : Color.FromArgb(252, 253, 255);
        Invalidate(true);
    }

    private void WireSelection(Control root)
    {
        if (root is not Button)
        {
            root.Click += (_, _) => TemplateSelected?.Invoke(this, EventArgs.Empty);
        }

        foreach (Control child in root.Controls)
        {
            WireSelection(child);
        }
    }

    private void WireHoverState(Control root)
    {
        if (root is not Button)
        {
            root.MouseEnter += (_, _) =>
            {
                if (!_selected)
                {
                    _card.BackColor = Color.FromArgb(249, 251, 254);
                    _card.BorderColor = Color.FromArgb(228, 234, 242);
                    _card.Invalidate();
                }
            };
            root.MouseLeave += (_, _) =>
            {
                if (!_selected)
                {
                    ApplySelectedState();
                }
            };
        }

        foreach (Control child in root.Controls)
        {
            WireHoverState(child);
        }
    }

    private static string BuildGlyph(ScenarioTemplateSeed template)
    {
        return template.Category.Length >= 2
            ? template.Category[..2].ToUpperInvariant()
            : template.Name[..Math.Min(2, template.Name.Length)].ToUpperInvariant();
    }

    private static Control CreateTag(string text, Color accent)
    {
        return new Label
        {
            AutoSize = true,
            BackColor = Color.FromArgb(245, 247, 251),
            ForeColor = UiTheme.TextSecondary,
            Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
            Padding = new Padding(8, 4, 8, 4),
            Margin = new Padding(0, 0, 8, 8),
            Text = text
        };
    }

    private static Button CreateActionButton(string text, bool isPrimary)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            FlatStyle = FlatStyle.Flat,
            UseVisualStyleBackColor = false,
            BackColor = isPrimary ? UiTheme.Accent : UiTheme.SurfaceMuted,
            ForeColor = isPrimary ? Color.White : UiTheme.TextPrimary,
            Font = new Font("Segoe UI", 8.75f, isPrimary ? FontStyle.Bold : FontStyle.Regular),
            Padding = new Padding(12, 6, 12, 6),
            Margin = new Padding(0, 0, 8, 0)
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private static Label CreateBadgeLabel()
    {
        return new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 8.1f, FontStyle.Bold),
            Padding = new Padding(8, 4, 8, 4),
            Margin = new Padding(0, 8, 8, 0),
            Visible = false
        };
    }
}
