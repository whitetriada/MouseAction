using System.ComponentModel;
using MouseAction.Models;
using MouseAction.Rendering;

namespace MouseAction.Forms.Controls;

public sealed class WheelPreviewControl : Control
{
    private readonly RadialMenuRenderer _renderer = new();
    private MenuDefinition? _menu;
    private int _selectedIndex = -1;
    private int _hoveredIndex = -1;

    public WheelPreviewControl()
    {
        DoubleBuffered = true;
        BackColor = UiTheme.SurfaceMuted;
        Size = new Size(340, 340);
    }

    public event EventHandler<int>? SegmentSelected;

    public event EventHandler? EmptyAreaClicked;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public MenuDefinition? Menu
    {
        get => _menu;
        set
        {
            _menu = value;
            if (_menu is null || _selectedIndex >= _menu.Items.Count)
            {
                _selectedIndex = -1;
            }

            _hoveredIndex = -1;
            Invalidate();
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            if (_selectedIndex == value)
            {
                return;
            }

            _selectedIndex = value;
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        e.Graphics.Clear(BackColor);

        var renderBounds = _renderer.GetLayoutBounds(ClientRectangle);
        if (_menu is not null && _menu.Items.Count > 0)
        {
            var activeIndex = _hoveredIndex >= 0 ? _hoveredIndex : _selectedIndex;
            _renderer.Render(e.Graphics, renderBounds, _menu, activeIndex);
            return;
        }

        using var borderPen = new Pen(UiTheme.Border, 2f) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash };
        using var textBrush = new SolidBrush(UiTheme.TextSecondary);
        using var titleFont = new Font("Segoe UI", 11f, FontStyle.Bold);
        using var subtitleFont = new Font("Segoe UI", 9f, FontStyle.Regular);
        using var format = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };

        var outer = Rectangle.Inflate(renderBounds, -30, -30);
        e.Graphics.DrawEllipse(borderPen, outer);

        var centerBounds = new Rectangle(
            outer.Left + (outer.Width / 3),
            outer.Top + (outer.Height / 3),
            outer.Width / 3,
            outer.Height / 3);
        e.Graphics.DrawEllipse(borderPen, centerBounds);

        var titleRect = new RectangleF(0, Height / 2f - 12f, Width, 24f);
        var subtitleRect = new RectangleF(0, Height / 2f + 14f, Width, 20f);
        e.Graphics.DrawString("Wheel preview", titleFont, textBrush, titleRect, format);
        e.Graphics.DrawString("Select a menu to preview its layout", subtitleFont, textBrush, subtitleRect, format);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        var hoveredIndex = HitTestSegmentIndex(e.Location);
        Cursor = hoveredIndex >= 0 || _menu?.Items.Count == 0 ? Cursors.Hand : Cursors.Default;
        if (_hoveredIndex != hoveredIndex)
        {
            _hoveredIndex = hoveredIndex;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);

        if (_hoveredIndex != -1)
        {
            _hoveredIndex = -1;
            Cursor = Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);

        if (_menu is null)
        {
            EmptyAreaClicked?.Invoke(this, EventArgs.Empty);
            return;
        }

        if (_menu.Items.Count == 0)
        {
            EmptyAreaClicked?.Invoke(this, EventArgs.Empty);
            return;
        }

        var selectedIndex = HitTestSegmentIndex(e.Location);
        if (selectedIndex >= 0)
        {
            SelectedIndex = selectedIndex;
            SegmentSelected?.Invoke(this, selectedIndex);
        }
    }

    private int HitTestSegmentIndex(Point point)
    {
        if (_menu is null || _menu.Items.Count == 0)
        {
            return -1;
        }

        return _renderer.HitTest(_menu, _renderer.GetLayoutBounds(ClientRectangle), point);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _renderer.Dispose();
        }

        base.Dispose(disposing);
    }
}
