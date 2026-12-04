namespace Ledger;

sealed class SpendChart : Control
{
    public List<Slice> Slices { get; } = [];

    public SpendChart()
    {
        DoubleBuffered = true;
        BackColor = Theme.Surface;
        MinimumSize = new Size(280, 220);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(Theme.Surface);
        if (Slices.Count == 0)
        {
            TextRenderer.DrawText(g, "No expenses yet this month.", Font, ClientRectangle, Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.WordBreak);
            return;
        }
        var total = Slices.Sum(s => s.Cents);
        var side = Math.Min(160, Math.Min(Height - 16, Width / 2));
        var pie = new Rectangle(8, Math.Max(8, (Height - side) / 2), side, side);
        float start = -90;
        foreach (var slice in Slices)
        {
            var sweep = total == 0 ? 0 : 360f * slice.Cents / total;
            using var brush = new SolidBrush(slice.Color);
            g.FillPie(brush, pie, start, Math.Max(sweep, 0.4f));
            start += sweep;
        }
        var hole = side / 2;
        var inner = new Rectangle(pie.X + (side - hole) / 2, pie.Y + (side - hole) / 2, hole, hole);
        using (var holeBrush = new SolidBrush(Theme.Surface)) g.FillEllipse(holeBrush, inner);

        var legend = new Rectangle(pie.Right + 16, 8, Math.Max(40, Width - pie.Right - 24), Height - 16);
        var y = legend.Y;
        foreach (var slice in Slices)
        {
            var row = new Rectangle(legend.X, y, legend.Width, 22);
            using var swatch = new SolidBrush(slice.Color);
            g.FillRectangle(swatch, row.X, row.Y + 6, 10, 10);
            var share = total == 0 ? 0 : (int)Math.Round(100.0 * slice.Cents / total);
            var text = $"{slice.Label}   {Money.Format(slice.Cents)}   {share}%";
            TextRenderer.DrawText(g, text, Font, new Rectangle(row.X + 16, row.Y, row.Width - 16, row.Height), Theme.Ink,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            y += 24;
            if (y > legend.Bottom - 20) break;
        }
    }
}

static class Theme
{
    public static readonly Color Paper = Color.FromArgb(231, 223, 210);
    public static readonly Color Surface = Color.FromArgb(251, 248, 243);
    public static readonly Color Ink = Color.FromArgb(28, 25, 21);
    public static readonly Color Muted = Color.FromArgb(95, 88, 79);
    public static readonly Color Line = Color.FromArgb(217, 208, 195);
    public static readonly Color Pine = Color.FromArgb(23, 99, 69);
    public static readonly Color Clay = Color.FromArgb(143, 56, 40);
}
