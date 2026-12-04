namespace Ledger;

sealed class SpendChart : Control
{
    public List<Slice> Slices { get; } = [];

    public SpendChart()
    {
        DoubleBuffered = true;
        BackColor = Theme.Surface;
        ResizeRedraw = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.Clear(Theme.Surface);
        if (Slices.Count == 0)
        {
            TextRenderer.DrawText(g, "No expenses yet this month.", Font, ClientRectangle, Theme.Muted,
                TextFormatFlags.Left | TextFormatFlags.WordBreak);
            return;
        }

        var line = Math.Max(28, TextRenderer.MeasureText(g, "Housing $1,450.00", Font).Height + 10);
        var side = Math.Min(168, Math.Min(Math.Max(96, Height - 8), Math.Max(96, Width / 3)));
        var pie = new Rectangle(4, Math.Max(4, (Height - side) / 2), side, side);
        var total = Slices.Sum(s => s.Cents);
        float start = -90;
        foreach (var slice in Slices)
        {
            var sweep = total == 0 ? 0 : 360f * slice.Cents / total;
            using var brush = new SolidBrush(slice.Color);
            g.FillPie(brush, pie, start, Math.Max(sweep, 0.6f));
            start += sweep;
        }
        var hole = (int)(side * 0.58);
        var inner = new Rectangle(pie.X + (side - hole) / 2, pie.Y + (side - hole) / 2, hole, hole);
        using (var holeBrush = new SolidBrush(Theme.Surface)) g.FillEllipse(holeBrush, inner);

        var legendX = pie.Right + 18;
        var legendW = Math.Max(40, Width - legendX - 4);
        var y = Math.Max(0, (Height - line * Slices.Count) / 2);
        foreach (var slice in Slices)
        {
            if (y + line > Height) break;
            using var swatch = new SolidBrush(slice.Color);
            var box = Math.Max(10, line / 3);
            g.FillRectangle(swatch, legendX, y + (line - box) / 2, box, box);
            var share = total == 0 ? 0 : (int)Math.Round(100.0 * slice.Cents / total);
            var amount = Money.Format(slice.Cents) + "   " + share + "%";
            var textX = legendX + box + 10;
            var row = new Rectangle(textX, y, legendW - box - 10, line);
            var amountSize = TextRenderer.MeasureText(g, amount, Font);
            var nameWidth = Math.Max(40, row.Width - amountSize.Width - 8);
            TextRenderer.DrawText(g, slice.Label, Font, new Rectangle(row.X, row.Y, nameWidth, line), Theme.Ink,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, amount, Font, new Rectangle(row.Right - amountSize.Width, row.Y, amountSize.Width, line), Theme.Muted,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            y += line;
        }
    }
}

sealed class GoalBar : Control
{
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public int Maximum { get; set; } = 1;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public int Value { get; set; }

    public GoalBar()
    {
        Height = 16;
        DoubleBuffered = true;
        ResizeRedraw = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var track = new Rectangle(0, Math.Max(0, (Height - 12) / 2), Math.Max(1, Width - 1), 12);
        using var back = new SolidBrush(Theme.Line);
        g.FillRectangle(back, track);
        var fraction = Maximum <= 0 ? 0 : Math.Clamp(Value / (double)Maximum, 0, 1);
        var fill = (int)(track.Width * fraction);
        if (fill <= 0) return;
        using var fore = new SolidBrush(Theme.Pine);
        g.FillRectangle(fore, track.X, track.Y, Math.Max(4, fill), track.Height);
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
