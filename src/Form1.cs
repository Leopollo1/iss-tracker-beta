using System.Text.Json;

namespace SatelliteOrbitDashboard;

public partial class Form1 : Form
{
    private readonly System.Windows.Forms.Timer clockTimer = new();
    private readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(12) };
    private readonly List<Satellite> satellites = new();
    private Satellite? selected;
    private readonly MapPanel map = new();
    private readonly DataGridView table = new();
    private readonly Panel details = new();
    private readonly TextBox search = new();
    private readonly Button refreshButton = new();
    private readonly Label statusLabel = new();
    private Label utcLabel = new();

    public Form1()
    {
        InitializeComponent();
        LoadDemoData();
        BuildUi();
        clockTimer.Interval = 1000;
        clockTimer.Tick += (_, _) =>
        {
            utcLabel.Text = DateTime.UtcNow.ToString("dd MMM yyyy  HH:mm:ss UTC");
            map.Invalidate();
            if (selected != null) UpdateDetails();
        };
        clockTimer.Start();
        _ = RefreshLiveDataAsync();
    }

    private void BuildUi()
    {
        SuspendLayout();
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            BackColor = BackColor,
            Padding = new Padding(12)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 72));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var header = new Panel { Dock = DockStyle.Fill };
        var title = new Label
        {
            Text = "ORBIT SCOPE",
            Font = new Font("Segoe UI Semibold", 20, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(4, 4)
        };
        var subtitle = new Label
        {
            Text = "Satellite position and orbital dashboard",
            Font = new Font("Segoe UI", 9),
            ForeColor = Color.FromArgb(132, 167, 194),
            AutoSize = true,
            Location = new Point(6, 42)
        };
        utcLabel = new Label
        {
            Dock = DockStyle.Right,
            TextAlign = ContentAlignment.MiddleRight,
            Width = 260,
            ForeColor = Color.FromArgb(181, 204, 220),
            Font = new Font("Consolas", 10)
        };
        header.Controls.AddRange(new Control[] { title, subtitle, utcLabel });

        search.Text = "Search satellites";
        search.ForeColor = Color.Gray;
        search.Width = 220;
        search.Location = new Point(360, 18);
        search.GotFocus += (_, _) =>
        {
            if (search.Text == "Search satellites") { search.Text = ""; search.ForeColor = Color.White; }
        };
        search.LostFocus += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(search.Text)) { search.Text = "Search satellites"; search.ForeColor = Color.Gray; }
        };
        search.TextChanged += (_, _) => FilterTable();

        refreshButton.Text = "REFRESH LIVE DATA";
        refreshButton.FlatStyle = FlatStyle.Flat;
        refreshButton.FlatAppearance.BorderSize = 0;
        refreshButton.BackColor = Color.FromArgb(20, 120, 180);
        refreshButton.ForeColor = Color.White;
        refreshButton.Size = new Size(150, 34);
        refreshButton.Location = new Point(590, 12);
        refreshButton.Click += async (_, _) => await RefreshLiveDataAsync();

        statusLabel.Text = "OFFLINE  •  DEMO ORBITS";
        statusLabel.AutoSize = true;
        statusLabel.ForeColor = Color.FromArgb(255, 188, 95);
        statusLabel.Location = new Point(750, 22);
        header.Controls.AddRange(new Control[] { search, refreshButton, statusLabel });

        map.Dock = DockStyle.Fill;
        map.Satellites = satellites;

        ConfigureTable();
        details.BackColor = Color.FromArgb(12, 29, 47);
        details.Dock = DockStyle.Fill;

        root.Controls.Add(header, 0, 0);
        root.SetColumnSpan(header, 2);
        var left = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2 };
        left.RowStyles.Add(new RowStyle(SizeType.Percent, 62));
        left.RowStyles.Add(new RowStyle(SizeType.Percent, 38));
        left.Controls.Add(map, 0, 0);
        left.Controls.Add(table, 0, 1);
        root.Controls.Add(left, 0, 1);
        root.Controls.Add(details, 1, 1);
        Controls.Add(root);
        ResumeLayout();
    }

    private void ConfigureTable()
    {
        table.Dock = DockStyle.Fill;
        table.BackgroundColor = Color.FromArgb(10, 25, 41);
        table.BorderStyle = BorderStyle.None;
        table.GridColor = Color.FromArgb(25, 48, 68);
        table.EnableHeadersVisualStyles = false;
        table.ColumnHeadersHeight = 34;
        table.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(15, 43, 65);
        table.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(163, 194, 213);
        table.DefaultCellStyle.BackColor = Color.FromArgb(10, 25, 41);
        table.DefaultCellStyle.ForeColor = Color.FromArgb(220, 231, 238);
        table.DefaultCellStyle.SelectionBackColor = Color.FromArgb(22, 91, 126);
        table.DefaultCellStyle.SelectionForeColor = Color.White;
        table.RowHeadersVisible = false;
        table.AllowUserToAddRows = false;
        table.ReadOnly = true;
        table.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        table.MultiSelect = false;
        table.Columns.Add("Name", "SATELLITE");
        table.Columns.Add("Latitude", "LAT");
        table.Columns.Add("Longitude", "LON");
        table.Columns.Add("Altitude", "ALTITUDE");
        table.Columns["Name"].Width = 220;
        table.Columns["Latitude"].Width = 85;
        table.Columns["Longitude"].Width = 85;
        table.Columns["Altitude"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        table.SelectionChanged += (_, _) =>
        {
            if (table.SelectedRows.Count == 0) return;
            var name = table.SelectedRows[0].Cells["Name"].Value?.ToString();
            selected = satellites.FirstOrDefault(s => s.Name == name);
            map.Selected = selected;
            UpdateDetails();
        };
        RefreshTable();
    }

    private void FilterTable()
    {
        RefreshTable();
    }

    private void RefreshTable()
    {
        table.Rows.Clear();
        string query = search.Text == "Search satellites" ? "" : search.Text.Trim();
        foreach (var sat in satellites.Where(s => s.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).Take(30))
        {
            var (lat, lon, alt) = sat.GetPosition(DateTime.UtcNow);
            table.Rows.Add(sat.Name, $"{lat:+0.00;-0.00}°", $"{lon:+0.00;-0.00}°", $"{alt:0.0} km");
        }
        if (selected == null && satellites.Count > 0)
        {
            selected = satellites[0];
            map.Selected = selected;
            UpdateDetails();
        }
    }

    private void UpdateDetails()
    {
        if (selected == null) return;
        var (lat, lon, alt) = selected.GetPosition(DateTime.UtcNow);
        details.Controls.Clear();
        var title = new Label
        {
            Text = "SELECTED OBJECT",
            Location = new Point(20, 16),
            AutoSize = true,
            Font = new Font("Segoe UI", 8, FontStyle.Bold),
            ForeColor = Color.FromArgb(132, 167, 194)
        };
        var name = new Label
        {
            Text = selected.Name.ToUpperInvariant(),
            Location = new Point(20, 44),
            Size = new Size(details.Width - 40, 50),
            Font = new Font("Segoe UI Semibold", 16, FontStyle.Bold),
            ForeColor = Color.White
        };
        var norad = new Label
        {
            Text = $"NORAD  {selected.NoradId}",
            Location = new Point(20, 92),
            AutoSize = true,
            ForeColor = Color.FromArgb(181, 204, 220)
        };
        var panel = new Panel
        {
            Location = new Point(20, 126),
            Size = new Size(Math.Max(260, details.Width - 40), 220),
            BackColor = Color.FromArgb(15, 37, 58)
        };
        var y = 20;
        AddMetric(panel, "LATITUDE", $"{lat:+0.000;-0.000}°", ref y);
        AddMetric(panel, "LONGITUDE", $"{lon:+0.000;-0.000}°", ref y);
        AddMetric(panel, "ALTITUDE", $"{alt:0.0} km", ref y);
        AddMetric(panel, "VELOCITY", $"{Math.Sqrt(398600.4418 / Math.Max(alt + 6371, 6371)):0.000} km/s", ref y);
        AddMetric(panel, "INCLINATION", $"{selected.Inclination:0.00}°", ref y);
        details.Controls.AddRange(new Control[] { title, name, norad, panel });
    }

    private static void AddMetric(Panel parent, string label, string value, ref int y)
    {
        parent.Controls.Add(new Label
        {
            Text = label,
            Location = new Point(16, y),
            AutoSize = true,
            ForeColor = Color.FromArgb(132, 167, 194),
            Font = new Font("Segoe UI", 8)
        });
        parent.Controls.Add(new Label
        {
            Text = value,
            Location = new Point(150, y - 3),
            Size = new Size(150, 24),
            TextAlign = ContentAlignment.TopRight,
            ForeColor = Color.FromArgb(239, 246, 250),
            Font = new Font("Consolas", 11)
        });
        y += 43;
    }

    private async Task RefreshLiveDataAsync()
    {
        statusLabel.Text = "CONTACTING CELESTRAK...";
        refreshButton.Enabled = false;
        try
        {
            var urls = new[]
            {
                "https://celestrak.org/NORAD/elements/gp.php?GROUP=stations&FORMAT=json",
                "https://celestrak.org/NORAD/elements/gp.php?GROUP=active&FORMAT=json"
            };
            var fetched = new List<Satellite>();
            foreach (var url in urls)
            {
                using var response = await http.GetAsync(url);
                if (!response.IsSuccessStatusCode) continue;
                await using var stream = await response.Content.ReadAsStreamAsync();
                using var doc = await JsonDocument.ParseAsync(stream);
                foreach (var item in doc.RootElement.EnumerateArray())
                {
                    var sat = Satellite.FromJson(item);
                    if (sat != null) fetched.Add(sat);
                }
                if (fetched.Count > 0) break;
            }
            if (fetched.Count > 0)
            {
                satellites.Clear();
                satellites.AddRange(fetched.Take(80));
                if (selected != null)
                    selected = satellites.FirstOrDefault(s => s.Name == selected.Name) ?? satellites[0];
                else selected = satellites[0];
                map.Selected = selected;
                RefreshTable();
                statusLabel.Text = $"LIVE  •  {satellites.Count} OBJECTS";
                statusLabel.ForeColor = Color.FromArgb(104, 214, 171);
            }
            else
            {
                statusLabel.Text = "OFFLINE  •  DEMO ORBITS";
                statusLabel.ForeColor = Color.FromArgb(255, 188, 95);
            }
        }
        catch
        {
            statusLabel.Text = "OFFLINE  •  DEMO ORBITS";
            statusLabel.ForeColor = Color.FromArgb(255, 188, 95);
        }
        finally
        {
            refreshButton.Enabled = true;
        }
    }

    private void LoadDemoData()
    {
        satellites.AddRange(new[]
        {
            new Satellite("ISS (ZARYA)", "25544", 51.64, 51.6, 0.00055, 45, 341, 12),
            new Satellite("HUBBLE SPACE TELESCOPE", "20580", 28.47, 96.9, 0.00027, 18, 180, 280),
            new Satellite("NOAA 21", "54234", 98.74, 101.2, 0.0010, 120, 260, 3),
            new Satellite("TERRA", "25994", 98.2, 98.8, 0.0001, 70, 210, 145),
            new Satellite("AQUA", "27424", 98.2, 98.4, 0.0003, 40, 180, 250),
            new Satellite("LUCY", "49328", 8.2, 64.0, 0.12, 20, 320, 0),
            new Satellite("GPS BIIR-2", "24876", 55.0, 718, 0.01, 80, 100, 25),
            new Satellite("STARLINK-1007", "44713", 53.05, 95.5, 0.0002, 65, 240, 330),
            new Satellite("TIANGONG", "48274", 41.47, 92.9, 0.0004, 140, 210, 90),
            new Satellite("LAGEOS 1", "8820", 109.84, 225, 0.0045, 90, 350, 170),
            new Satellite("MOON", "MOON", 5.14, 655, 0.0549, 20, 125, 218),
        });
    }
}
