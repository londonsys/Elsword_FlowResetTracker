using System.Drawing;
using System.Windows.Forms;

// A frozen screenshot lets the user select a rectangle just like Snipping Tool.
sealed class SearchAreaPicker : Form
{
    private readonly Bitmap screenshot;
    private Point start;
    private Rectangle selection;
    private bool dragging;
    public Rectangle SelectedArea { get; private set; }

    public SearchAreaPicker(Rectangle screen, Bitmap screenshot)
    {
        this.screenshot = screenshot;
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = screen;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        KeyPreview = true;
        Cursor = Cursors.Cross;
    }

    private Point Inside(Point point)
    {
        return new Point(Math.Clamp(point.X, 0, ClientSize.Width),
                         Math.Clamp(point.Y, 0, ClientSize.Height));
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right)
        {
            DialogResult = DialogResult.Cancel;
        }
        if (e.Button == MouseButtons.Left)
        {
            start = Inside(e.Location);
            selection = Rectangle.Empty;
            dragging = true;
            Capture = true;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (!dragging) return;
        Point end = Inside(e.Location);
        selection = Rectangle.FromLTRB(Math.Min(start.X, end.X), Math.Min(start.Y, end.Y),
                                      Math.Max(start.X, end.X), Math.Max(start.Y, end.Y));
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || !dragging) return;
        OnMouseMove(e);
        dragging = false;
        Capture = false;
        if (selection.Width >= 64 && selection.Height >= 64)
        {
            SelectedArea = selection;
            DialogResult = DialogResult.OK;
        }
        else
        {
            selection = Rectangle.Empty;
            Invalidate();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape) DialogResult = DialogResult.Cancel;
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.DrawImageUnscaled(screenshot, 0, 0);
        using SolidBrush dim = new SolidBrush(Color.FromArgb(110, Color.Black));
        g.FillRectangle(dim, ClientRectangle);
        if (selection.Width > 0 && selection.Height > 0)
        {
            g.DrawImage(screenshot, selection, selection, GraphicsUnit.Pixel);
            using Pen border = new Pen(Color.Cyan, 2);
            g.DrawRectangle(border, selection);
        }
        using Font font = new Font("Arial", 15, FontStyle.Bold, GraphicsUnit.Pixel);
        string instructions = "Drag around the entire buff bar (minimum 64 x 64). Esc / right-click to cancel.";
        SizeF size = g.MeasureString(instructions, font);
        g.FillRectangle(Brushes.Black, 10, 10, size.Width + 16, size.Height + 12);
        g.DrawString(instructions, font, Brushes.White, 18, 16);
    }
}
