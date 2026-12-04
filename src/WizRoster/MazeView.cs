using WizRoster.Core.Model;
using WizRoster.Core.Scenario;

namespace WizRoster;

/// <summary>
/// The map of one maze level (20×20). East is right and north is up. Walls are drawn a little inside each square,
/// so a wall from one side only (one-way) or a door seen from one side only draws a line on just one side.
/// </summary>
internal sealed class MazeView : Control
{
    private const int Cell = 28;
    private const int Margin_ = 24;
    private const int Inset = 2;

    private static readonly Color RoomColor = Color.FromArgb(255, 236, 200);
    private static readonly Color DarkColor = Color.FromArgb(150, 150, 150);
    private static readonly Color RockColor = Color.FromArgb(200, 180, 160);
    private static readonly Color HoverColor = Color.FromArgb(120, 180, 255);

    private MazeLevel? _level;
    private (int X, int Y)? _hover;

    public MazeView()
    {
        DoubleBuffered = true;
        BackColor = Color.White;
        Size = new Size(Margin_ * 2 + Cell * MazeLevel.Size, Margin_ * 2 + Cell * MazeLevel.Size);
        Font = new Font(DefaultFont.FontFamily, 9f);
    }

    /// <summary>Raised when the square under the mouse changes (null when it leaves).</summary>
    public event Action<(int X, int Y)?>? HoverChanged;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public MazeLevel? Level
    {
        get => _level;
        set
        {
            _level = value;
            Invalidate();
        }
    }

    private Rectangle CellRect(int x, int y) =>
        new(Margin_ + x * Cell, Margin_ + (MazeLevel.Size - 1 - y) * Cell, Cell, Cell);

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int x = (e.X - Margin_) / Cell, y = MazeLevel.Size - 1 - (e.Y - Margin_) / Cell;
        (int, int)? hover = e.X >= Margin_ && e.Y >= Margin_ && x < MazeLevel.Size && y >= 0 ? (x, y) : null;
        if (hover != _hover)
        {
            _hover = hover;
            Invalidate();
            HoverChanged?.Invoke(hover);
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hover != null)
        {
            _hover = null;
            Invalidate();
            HoverChanged?.Invoke(null);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        using var gridPen = new Pen(Color.FromArgb(225, 225, 225));
        using var labelBrush = new SolidBrush(SystemColors.GrayText);
        var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        // Coordinates
        for (int i = 0; i < MazeLevel.Size; i++)
        {
            var col = CellRect(i, 0);
            g.DrawString(i.ToString(), Font, labelBrush, new RectangleF(col.X, col.Bottom, Cell, Margin_), center);
            var row = CellRect(0, i);
            g.DrawString(i.ToString(), Font, labelBrush, new RectangleF(0, row.Y, Margin_, Cell), center);
        }
        if (_level is not { } level)
            return;

        // Square backgrounds and symbols
        for (int x = 0; x < MazeLevel.Size; x++)
        {
            for (int y = 0; y < MazeLevel.Size; y++)
            {
                var r = CellRect(x, y);
                int k = level.SpecialAt(x, y);
                int type = k == 0 ? 0 : level.SquareType(k);
                Color? fill = _hover == (x, y) ? HoverColor
                    : type == MazeLevel.SquareDark ? DarkColor
                    : type == MazeLevel.SquareRock ? RockColor
                    : level.IsRoom(x, y) ? RoomColor
                    : null;
                if (fill is Color c)
                {
                    using var b = new SolidBrush(c);
                    g.FillRectangle(b, r);
                }
                g.DrawRectangle(gridPen, r);
                if (k != 0 && type is not (MazeLevel.SquareDark or MazeLevel.SquareRock))
                    g.DrawString(MazeInfo.Symbol(level, k), Font, Brushes.DarkRed, r, center);
            }
        }

        // Walls (moved Inset inside the square)
        using var wallPen = new Pen(Color.Black, 2);
        using var doorPen = new Pen(Color.RoyalBlue, 3);
        using var hiddenPen = new Pen(Color.OrangeRed, 3) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash };
        for (int x = 0; x < MazeLevel.Size; x++)
        {
            for (int y = 0; y < MazeLevel.Size; y++)
            {
                var r = CellRect(x, y);
                int l = r.Left + Inset, t = r.Top + Inset, rt = r.Right - Inset, b = r.Bottom - Inset;
                DrawWall(g, level.WallAt(x, y, Direction.North), l, t, rt, t, wallPen, doorPen, hiddenPen);
                DrawWall(g, level.WallAt(x, y, Direction.South), l, b, rt, b, wallPen, doorPen, hiddenPen);
                DrawWall(g, level.WallAt(x, y, Direction.West), l, t, l, b, wallPen, doorPen, hiddenPen);
                DrawWall(g, level.WallAt(x, y, Direction.East), rt, t, rt, b, wallPen, doorPen, hiddenPen);
            }
        }
    }

    private static void DrawWall(Graphics g, Wall wall, int x1, int y1, int x2, int y2, Pen wallPen, Pen doorPen, Pen hiddenPen)
    {
        switch (wall)
        {
            case Wall.Wall:
                g.DrawLine(wallPen, x1, y1, x2, y2);
                break;
            case Wall.Door:
                // Door: wall at both ends, the door in the middle
                int mx1 = x1 + (x2 - x1) / 4, my1 = y1 + (y2 - y1) / 4, mx2 = x2 - (x2 - x1) / 4, my2 = y2 - (y2 - y1) / 4;
                g.DrawLine(wallPen, x1, y1, mx1, my1);
                g.DrawLine(wallPen, mx2, my2, x2, y2);
                g.DrawLine(doorPen, mx1, my1, mx2, my2);
                break;
            case Wall.HiddenDoor:
                g.DrawLine(hiddenPen, x1, y1, x2, y2);
                break;
        }
    }
}
