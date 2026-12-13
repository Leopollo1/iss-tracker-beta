using System.Drawing.Drawing2D;

namespace SatelliteOrbitDashboard;

public sealed class MapPanel : Panel
{
    public List<Satellite> Satellites { get; set; } = new();
    public Satellite? Selected { get; set; }

    private readonly PointF[][] continents =
    {
        new[] { P(-168,-10), P(-140,58), P(-125,72), P(-95,68), P(-66,50), P(-52,20), P(-78,8), P(-105,18), P(-115,28), P(-168,-10) },
        new[] { P(-82,10), P(-68,-20), P(-53,-55), P(-35,-22), P(-48,5), P(-82,10) },
        new[] { P(-18,36), P(5,71), P(42,70), P(62,55), P(40,35), P(30,12), P(-18,36) },
        new[] { P(-17,36), P(12,37), P(51,12), P(38,-35), P(18,-35), P(-17,36) },
        new[] { P(68,56), P(105,70), P(150,58), P(178,50), P(140,20), P(110,10), P(78,22), P(68,56) },
        new[] { P(112,-10), P(153,-12), P(151,-38), P(112,-34), P(112,-10) },
        new[] { P(-180,-78), P(-100,-72), P(-20,-78), P(65,-70), P(180,-78), P(-180,-78) }
    };

    public MapPanel()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Color.FromArgb(7, 20, 33);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);

        using var ocean = new SolidBrush(Color.FromArgb(7, 26, 43));
        g.FillRectangle(ocean, ClientRectangle);

        float left = 12, top = 12, width = Width - 24, height = Height - 24;
        using var gridPen = new Pen(Color.FromArgb(28, 58, 78));
        using var gridLabel = new Font("Consolas", 7);
        using var gridBrush = new SolidBrush(Color.FromArgb(90, 125, 145));

        for (int lon = -180; lon <= 180; lon += 30)
        {
            float x = left + (lon + 180) / 360f * width;
            g.DrawLine(gridPen, x, top, x, top + height);
        }
        for (int lat = -60; lat <= 60; lat += 30)
        {
            float y = top + (90 - lat) / 180f * height;
            g.DrawLine(gridPen, left, y, left + width, y);
        }

        using var land = new SolidBrush(Color.FromArgb(20, 52, 72));
        using var landBorder = new Pen(Color.FromArgb(39, 80, 100));
        foreach (var continent in continents)
        {
            var points = continent.Select(point => MapPoint(point.X, point.Y, left, top, width, height)).ToArray();
            g.FillPolygon(land, points);
            g.DrawPolygon(landBorder, points);
        }

        g.DrawString("90°N", gridLabel, gridBrush, left + 3, top + 3);
        g.DrawString("0°", gridLabel, gridBrush, left + 3, top + height / 2);
        g.DrawString("90°S", gridLabel, gridBrush, left + 3, top + height - 14);

        var now = DateTime.UtcNow;
        foreach (var sat in Satellites)
        {
            var (lat, lon, _) = sat.GetPosition(now);
            var p = MapPoint((float)lon, (float)lat, left, top, width, height);
            bool isSelected = ReferenceEquals(sat, Selected);
            if (isSelected)
            {
                using var halo = new SolidBrush(Color.FromArgb(80, 71, 191, 255));
                g.FillEllipse(halo, p.X - 10, p.Y - 10, 20, 20);
            }
            using var marker = new SolidBrush(isSelected
                ? Color.FromArgb(255, 110, 202, 255)
                : Color.FromArgb(210, 255, 190, 95));
            g.FillEllipse(marker, p.X - (isSelected ? 4 : 2.5f), p.Y - (isSelected ? 4 : 2.5f),
                isSelected ? 8 : 5, isSelected ? 8 : 5);
        }

        if (Selected != null)
        {
            var (lat, lon, alt) = Selected.GetPosition(now);
            var p = MapPoint((float)lon, (float)lat, left, top, width, height);
            string label = $"{Selected.Name}  •  {alt:0} km";
            var size = g.MeasureString(label, gridLabel);
            float lx = Math.Clamp(p.X + 10, left + 2, left + width - size.Width - 2);
            float ly = Math.Clamp(p.Y - 22, top + 2, top + height - size.Height - 2);
            using var labelBack = new SolidBrush(Color.FromArgb(220, 10, 32, 50));
            g.FillRectangle(labelBack, lx - 5, ly - 4, size.Width + 10, size.Height + 8);
            g.DrawString(label, gridLabel, Brushes.White, lx, ly);
        }
    }

    private static PointF MapPoint(float lon, float lat, float left, float top, float width, float height)
        => new(left + (lon + 180) / 360f * width,
               top + (90 - lat) / 180f * height);

    private static PointF P(float lon, float lat) => new(lon, lat);
}
