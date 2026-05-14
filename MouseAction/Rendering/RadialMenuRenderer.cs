using System.Drawing.Drawing2D;
using MouseAction.Models;

namespace MouseAction.Rendering;

public sealed class RadialMenuRenderer : IDisposable
{
    private readonly Dictionary<string, Image> _iconCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly Font _titleFont = new("Segoe UI", 10f, FontStyle.Bold);
    private readonly Font _iconFallbackFont = new("Segoe UI", 18f, FontStyle.Bold);
    private readonly Font _centerTitleFont = new("Segoe UI", 11f, FontStyle.Bold);
    private readonly Font _centerHintFont = new("Segoe UI", 8.5f, FontStyle.Regular);

    public Rectangle GetLayoutBounds(Rectangle clientBounds)
    {
        var inset = Math.Max(14, Math.Min(clientBounds.Width, clientBounds.Height) / 18);
        return Rectangle.Inflate(clientBounds, -inset, -inset);
    }

    public void Render(Graphics graphics, Rectangle bounds, MenuDefinition menu, int hoveredIndex)
    {
        ArgumentNullException.ThrowIfNull(graphics);
        ArgumentNullException.ThrowIfNull(menu);

        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

        var center = new PointF(bounds.Left + (bounds.Width / 2f), bounds.Top + (bounds.Height / 2f));
        var outerRadius = Math.Min(bounds.Width, bounds.Height) / 2f - 12f;
        var innerRadius = outerRadius * 0.38f;

        DrawSoftShadow(graphics, center, outerRadius + 10f);
        DrawSegments(graphics, menu, hoveredIndex, center, outerRadius, innerRadius);
        DrawCenter(graphics, menu, center, innerRadius);
    }

    public int HitTest(MenuDefinition menu, Rectangle bounds, Point point)
    {
        ArgumentNullException.ThrowIfNull(menu);

        if (menu.Items.Count == 0)
        {
            return -1;
        }

        var centerX = bounds.Left + (bounds.Width / 2f);
        var centerY = bounds.Top + (bounds.Height / 2f);
        var dx = point.X - centerX;
        var dy = point.Y - centerY;
        var distance = Math.Sqrt((dx * dx) + (dy * dy));
        var outerRadius = Math.Min(bounds.Width, bounds.Height) / 2f - 12f;
        var innerRadius = outerRadius * 0.38f;

        if (distance < innerRadius || distance > outerRadius)
        {
            return -1;
        }

        var angle = Math.Atan2(dy, dx) * (180d / Math.PI) + 90d;
        if (angle < 0)
        {
            angle += 360d;
        }

        var segmentAngle = 360d / menu.Items.Count;
        var index = (int)(angle / segmentAngle);

        if (index < 0 || index >= menu.Items.Count)
        {
            return -1;
        }

        return menu.Items[index].IsEnabled ? index : -1;
    }

    private void DrawSegments(Graphics graphics, MenuDefinition menu, int hoveredIndex, PointF center, float outerRadius, float innerRadius)
    {
        if (menu.Items.Count == 0)
        {
            return;
        }

        var sweepAngle = 360f / menu.Items.Count;
        var gapAngle = Math.Min(2.6f, sweepAngle * 0.08f);

        for (var index = 0; index < menu.Items.Count; index++)
        {
            var item = menu.Items[index];
            var startAngle = -90f + (index * sweepAngle);
            var isHovered = hoveredIndex == index;
            var baseColor = ParseColor(item.ColorHex, item.IsEnabled ? Color.DodgerBlue : Color.Gray);
            var visualStartAngle = startAngle + (gapAngle / 2f);
            var visualSweepAngle = sweepAngle - gapAngle;
            var fillColor = item.IsEnabled
                ? (isHovered ? Lighten(baseColor, 0.18f) : baseColor)
                : ControlPaint.Dark(baseColor, 0.35f);

            using var segmentPath = CreateSegmentPath(center, outerRadius, innerRadius, visualStartAngle, visualSweepAngle);
            using var fillBrush = new SolidBrush(Color.FromArgb(item.IsEnabled ? 232 : 166, fillColor));
            using var borderPen = new Pen(isHovered ? Color.FromArgb(240, Color.White) : Color.FromArgb(70, Color.White), isHovered ? 2.2f : 1.1f);
            graphics.FillPath(fillBrush, segmentPath);
            graphics.DrawPath(borderPen, segmentPath);
            if (isHovered)
            {
                using var glowBrush = new SolidBrush(Color.FromArgb(28, Color.White));
                graphics.FillPath(glowBrush, segmentPath);
            }

            DrawSegmentContent(graphics, item, center, outerRadius, innerRadius, visualStartAngle, visualSweepAngle, item.IsEnabled);
        }

        using var rimPen = new Pen(Color.FromArgb(108, 255, 255, 255), 1.3f);
        graphics.DrawEllipse(rimPen, center.X - outerRadius, center.Y - outerRadius, outerRadius * 2f, outerRadius * 2f);
    }

    private void DrawSegmentContent(Graphics graphics, MenuItemDefinition item, PointF center, float outerRadius, float innerRadius, float startAngle, float sweepAngle, bool isEnabled)
    {
        var midAngle = startAngle + (sweepAngle / 2f);
        var radians = (Math.PI / 180d) * midAngle;
        var contentRadius = innerRadius + ((outerRadius - innerRadius) * 0.56f);

        var iconPoint = new PointF(
            center.X + (float)Math.Cos(radians) * (contentRadius - 18f),
            center.Y + (float)Math.Sin(radians) * (contentRadius - 18f));

        var titlePoint = new PointF(
            center.X + (float)Math.Cos(radians) * (contentRadius + 16f),
            center.Y + (float)Math.Sin(radians) * (contentRadius + 16f));

        DrawIcon(graphics, item, iconPoint, isEnabled);

        var textRectangle = new RectangleF(titlePoint.X - 52f, titlePoint.Y - 18f, 104f, 40f);
        using var textBrush = new SolidBrush(isEnabled ? Color.White : Color.Gainsboro);
        using var format = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisWord
        };

        graphics.DrawString(item.Title, _titleFont, textBrush, textRectangle, format);
    }

    private void DrawIcon(Graphics graphics, MenuItemDefinition item, PointF location, bool isEnabled)
    {
        const float iconSize = 28f;
        var imageRectangle = new RectangleF(location.X - (iconSize / 2f), location.Y - (iconSize / 2f), iconSize, iconSize);

        if (!string.IsNullOrWhiteSpace(item.IconPath) && File.Exists(item.IconPath))
        {
            try
            {
                if (!_iconCache.TryGetValue(item.IconPath, out var image))
                {
                    image = Image.FromFile(item.IconPath);
                    _iconCache[item.IconPath] = image;
                }

                graphics.DrawImage(image, imageRectangle);
                return;
            }
            catch
            {
            }
        }

        var fallbackText = string.IsNullOrWhiteSpace(item.Title)
            ? "?"
            : item.Title[0].ToString().ToUpperInvariant();

        using var brush = new SolidBrush(isEnabled ? Color.White : Color.Gainsboro);
        using var format = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };

        graphics.DrawString(fallbackText, _iconFallbackFont, brush, imageRectangle, format);
    }

    private void DrawCenter(Graphics graphics, MenuDefinition menu, PointF center, float innerRadius)
    {
        var centerBounds = new RectangleF(
            center.X - innerRadius + 8f,
            center.Y - innerRadius + 8f,
            (innerRadius * 2f) - 16f,
            (innerRadius * 2f) - 16f);

        using var shadowBrush = new SolidBrush(Color.FromArgb(90, 0, 0, 0));
        graphics.FillEllipse(shadowBrush, RectangleF.Inflate(centerBounds, 4f, 4f));

        using var fillBrush = new LinearGradientBrush(centerBounds, Color.FromArgb(36, 36, 44), Color.FromArgb(20, 20, 28), 90f);
        using var borderPen = new Pen(Color.FromArgb(165, 255, 255, 255), 1.8f);
        using var accentPen = new Pen(Color.FromArgb(130, 129, 173, 255), 3.2f);
        graphics.FillEllipse(fillBrush, centerBounds);
        graphics.DrawEllipse(accentPen, RectangleF.Inflate(centerBounds, 2f, 2f));
        graphics.DrawEllipse(borderPen, centerBounds);

        using var titleBrush = new SolidBrush(Color.White);
        using var hintBrush = new SolidBrush(Color.FromArgb(210, 210, 210));
        using var format = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };

        var titleBounds = new RectangleF(centerBounds.Left + 12f, centerBounds.Top + 18f, centerBounds.Width - 24f, centerBounds.Height / 2f - 10f);
        var hintBounds = new RectangleF(centerBounds.Left + 12f, centerBounds.Top + (centerBounds.Height / 2f) - 2f, centerBounds.Width - 24f, centerBounds.Height / 2f - 12f);

        graphics.DrawString(string.IsNullOrWhiteSpace(menu.Name) ? "MouseAction" : menu.Name, _centerTitleFont, titleBrush, titleBounds, format);
        graphics.DrawString("Esc or click outside", _centerHintFont, hintBrush, hintBounds, format);
    }

    private static void DrawSoftShadow(Graphics graphics, PointF center, float radius)
    {
        for (var index = 0; index < 5; index++)
        {
            var alpha = 22 - (index * 4);
            using var brush = new SolidBrush(Color.FromArgb(alpha, 0, 0, 0));
            var shadowRect = new RectangleF(
                center.X - radius - index,
                center.Y - radius - index,
                (radius * 2f) + (index * 2f),
                (radius * 2f) + (index * 2f));
            graphics.FillEllipse(brush, shadowRect);
        }
    }

    private static GraphicsPath CreateSegmentPath(PointF center, float outerRadius, float innerRadius, float startAngle, float sweepAngle)
    {
        var path = new GraphicsPath();
        var outerRect = new RectangleF(center.X - outerRadius, center.Y - outerRadius, outerRadius * 2f, outerRadius * 2f);
        var innerRect = new RectangleF(center.X - innerRadius, center.Y - innerRadius, innerRadius * 2f, innerRadius * 2f);

        path.AddArc(outerRect, startAngle, sweepAngle);
        path.AddArc(innerRect, startAngle + sweepAngle, -sweepAngle);
        path.CloseFigure();
        return path;
    }

    private static Color ParseColor(string colorHex, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(colorHex))
        {
            return fallback;
        }

        try
        {
            return ColorTranslator.FromHtml(colorHex);
        }
        catch
        {
            return fallback;
        }
    }

    private static Color Lighten(Color color, float amount)
    {
        var r = color.R + ((255 - color.R) * amount);
        var g = color.G + ((255 - color.G) * amount);
        var b = color.B + ((255 - color.B) * amount);
        return Color.FromArgb((int)r, (int)g, (int)b);
    }

    public void Dispose()
    {
        foreach (var image in _iconCache.Values)
        {
            image.Dispose();
        }
        _iconCache.Clear();
        _titleFont.Dispose();
        _iconFallbackFont.Dispose();
        _centerTitleFont.Dispose();
        _centerHintFont.Dispose();
    }
}
