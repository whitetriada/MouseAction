using System.ComponentModel;

namespace MouseAction.Forms.Controls;

public sealed class SectionHeader : UserControl
{
    private readonly Label _titleLabel = new();
    private readonly Label _subtitleLabel = new();

    public SectionHeader()
    {
        AutoSize = true;
        Dock = DockStyle.Top;
        BackColor = Color.Transparent;
        Padding = new Padding(0, 0, 0, 12);

        _titleLabel.AutoSize = true;
        _titleLabel.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
        _titleLabel.ForeColor = UiTheme.TextPrimary;
        _titleLabel.Dock = DockStyle.Top;

        _subtitleLabel.AutoSize = true;
        _subtitleLabel.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
        _subtitleLabel.ForeColor = UiTheme.TextSecondary;
        _subtitleLabel.Dock = DockStyle.Top;
        _subtitleLabel.Padding = new Padding(0, 4, 0, 0);

        Controls.Add(_subtitleLabel);
        Controls.Add(_titleLabel);
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Title
    {
        get => _titleLabel.Text;
        set => _titleLabel.Text = value;
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Subtitle
    {
        get => _subtitleLabel.Text;
        set => _subtitleLabel.Text = value;
    }
}
