using MouseAction.Models;
using MouseAction.Rendering;

namespace MouseAction.Forms;

public delegate void MenuItemInvokedEventHandler(object? sender, MenuItemDefinition item);

public sealed class RadialMenuForm : Form
{
    private readonly MenuDefinition _menu;
    private readonly RadialMenuRenderer _renderer = new();
    private readonly System.Windows.Forms.Timer _animationTimer = new() { Interval = 15 };
    private int _hoveredIndex = -1;
    private bool _isDismissing;
    private MenuItemDefinition? _selectedItemToInvoke;

    public event MenuItemInvokedEventHandler? MenuItemInvoked;

    public RadialMenuForm(MenuDefinition menu, Point cursorPosition)
    {
        _menu = menu;

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        KeyPreview = true;
        DoubleBuffered = true;
        BackColor = Color.Magenta;
        TransparencyKey = Color.Magenta;
        ClientSize = new Size(420, 420);
        Opacity = 0d;

        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);

        PositionNearCursor(cursorPosition);

        _animationTimer.Tick += AnimationTimer_Tick;
        MouseMove += RadialMenuForm_MouseMove;
        MouseDown += RadialMenuForm_MouseDown;
        Deactivate += (_, _) => BeginDismiss();
    }

    public void BeginDismiss()
    {
        if (_isDismissing)
        {
            return;
        }

        _isDismissing = true;
        _animationTimer.Start();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _animationTimer.Start();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(BackColor);
        _renderer.Render(e.Graphics, _renderer.GetLayoutBounds(ClientRectangle), _menu, _hoveredIndex);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape)
        {
            BeginDismiss();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _animationTimer.Dispose();
        _renderer.Dispose();
        base.OnFormClosed(e);

        if (_selectedItemToInvoke is not null)
        {
            MenuItemInvoked?.Invoke(this, _selectedItemToInvoke);
        }
    }

    private void AnimationTimer_Tick(object? sender, EventArgs e)
    {
        const double step = 0.22d;

        if (_isDismissing)
        {
            Opacity = Math.Max(0d, Opacity - step);

            if (Opacity <= 0d)
            {
                _animationTimer.Stop();
                Close();
            }

            return;
        }

        Opacity = Math.Min(1d, Opacity + step);
        if (Opacity >= 1d)
        {
            _animationTimer.Stop();
        }
    }

    private void RadialMenuForm_MouseMove(object? sender, MouseEventArgs e)
    {
        var newIndex = _renderer.HitTest(_menu, _renderer.GetLayoutBounds(ClientRectangle), e.Location);
        if (newIndex == _hoveredIndex)
        {
            return;
        }

        _hoveredIndex = newIndex;
        Invalidate();
    }

    private void RadialMenuForm_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right)
        {
            BeginDismiss();
            return;
        }

        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        var index = _renderer.HitTest(_menu, _renderer.GetLayoutBounds(ClientRectangle), e.Location);
        if (index < 0)
        {
            BeginDismiss();
            return;
        }

        _selectedItemToInvoke = _menu.Items[index];
        BeginDismiss();
    }

    private void PositionNearCursor(Point cursorPosition)
    {
        var screenBounds = Screen.FromPoint(cursorPosition).WorkingArea;
        var x = Math.Clamp(cursorPosition.X - (Width / 2), screenBounds.Left, screenBounds.Right - Width);
        var y = Math.Clamp(cursorPosition.Y - (Height / 2), screenBounds.Top, screenBounds.Bottom - Height);
        Location = new Point(x, y);
    }
}
