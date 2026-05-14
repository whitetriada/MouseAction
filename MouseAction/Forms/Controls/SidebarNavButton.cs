using System.ComponentModel;

namespace MouseAction.Forms.Controls;

public sealed class SidebarNavButton : Button
{
    private bool _selected;
    private bool _hovered;

    public SidebarNavButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Height = 48;
        Width = 180;
        Dock = DockStyle.Top;
        TextAlign = ContentAlignment.MiddleLeft;
        Padding = new Padding(18, 0, 18, 0);
        Font = new Font("Segoe UI", 10f, FontStyle.Bold);
        Cursor = Cursors.Hand;
        UseVisualStyleBackColor = false;
        BackColor = UiTheme.SidebarBackground;
        ForeColor = UiTheme.SidebarForeground;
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
            ApplyState();
        }
    }

    protected override void OnCreateControl()
    {
        base.OnCreateControl();
        ApplyState();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hovered = true;
        ApplyState();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hovered = false;
        ApplyState();
    }

    private void ApplyState()
    {
        if (_selected)
        {
            BackColor = UiTheme.SidebarSelection;
            ForeColor = Color.White;
            return;
        }

        BackColor = _hovered ? Color.FromArgb(38, 45, 56) : UiTheme.SidebarBackground;
        ForeColor = UiTheme.SidebarForeground;
    }
}
