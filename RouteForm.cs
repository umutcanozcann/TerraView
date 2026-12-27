using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json;

namespace MapsApp
{
    // Ana pencereden alınan anlık durum kopyası (canlı bağ yok; "Yenile" ile tazelenir)
    public class RouteSnapshot
    {
        public List<KmlLayer> Layers;
        public int MapStyleIndex;
        public bool TerrainEnabled;
        public double Exaggeration;
    }

    public class RouteStop
    {
        public double Lat, Lng;
        public string Name;
        public DateTime Arrival, Departure;
        public int Count;
        public int Key;   // birleşik bölge (canonical baz) indeksi
    }

    public class RouteForm : Form
    {
        private WebView2 webView;
        private ComboBox cmbDay;
        private DateTimePicker dtStart, dtEnd;
        private CheckedListBox clbLayers;
        private ListView lvStops;
        private Label lblRouteInfo;
        private NumericUpDown numMergeRadius;
        private NumericUpDown numMinDwell;
        private CheckBox chkEventLight;
        private bool suppressUi = false;
        private DateTime dataMin = DateTime.Today, dataMax = DateTime.Today;

        private Func<RouteSnapshot> snapshotProvider;
        private RouteSnapshot snap;
        private bool mapReady = false;
        private bool initialSent = false;
        private Timer readyFallback;

        public RouteForm(Func<RouteSnapshot> provider)
        {
            snapshotProvider = provider;
            snap = provider();
            InitializeComponent();
            this.Load += RouteForm_Load;
        }

        private void InitializeComponent()
        {
            this.AutoScaleMode = AutoScaleMode.Dpi;
            this.AutoScaleDimensions = new SizeF(96f, 96f);
            this.Text = Loc.t("route_title");
            this.Size = new Size(1350, 860);
            this.MinimumSize = new Size(900, 600);
            this.StartPosition = FormStartPosition.CenterScreen;

            webView = new WebView2();
            webView.Dock = DockStyle.Fill;

            var sidePanel = new Panel();
            sidePanel.Width = 360;
            sidePanel.Dock = DockStyle.Right;
            sidePanel.Padding = new Padding(8);
            sidePanel.BackColor = Color.FromArgb(240, 240, 240);

            int y = 10;

            var btnRefresh = new Button();
            btnRefresh.Text = Loc.t("btn_refresh");
            btnRefresh.Location = new Point(10, y);
            btnRefresh.Size = new Size(338, 30);
            btnRefresh.Click += (s, e) => {
                snap = snapshotProvider();
                PopulateControls();
                SendMapState();
                Redraw();
            };
            y += 38;

            var lblDay = new Label();
            lblDay.Text = Loc.t("lbl_day");
            lblDay.Location = new Point(10, y + 5);
            lblDay.Size = new Size(40, 22);

            cmbDay = new ComboBox();
            cmbDay.Location = new Point(55, y);
            cmbDay.Size = new Size(293, 26);
            cmbDay.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbDay.SelectedIndexChanged += (s, e) => ApplyDayPreset();
            y += 32;

            // Serbest tarih+saat aralığı (gece 22:00 -> ertesi 03:00 gibi gün aşan
            // aralıklar için); gün seçici yalnızca bu ikisini dolduran bir ön ayar
            var lblStart = new Label();
            lblStart.Text = Loc.t("lbl_start");
            lblStart.Location = new Point(10, y + 5);
            lblStart.Size = new Size(75, 22);

            dtStart = new DateTimePicker();
            dtStart.Format = DateTimePickerFormat.Custom;
            dtStart.CustomFormat = "dd.MM.yyyy HH:mm";
            dtStart.ShowUpDown = true;
            dtStart.Location = new Point(90, y);
            dtStart.Size = new Size(160, 26);
            dtStart.ValueChanged += (s, e) => { if (!suppressUi) Redraw(); };
            y += 30;

            var lblEnd = new Label();
            lblEnd.Text = Loc.t("lbl_end");
            lblEnd.Location = new Point(10, y + 5);
            lblEnd.Size = new Size(75, 22);

            dtEnd = new DateTimePicker();
            dtEnd.Format = DateTimePickerFormat.Custom;
            dtEnd.CustomFormat = "dd.MM.yyyy HH:mm";
            dtEnd.ShowUpDown = true;
            dtEnd.Location = new Point(90, y);
            dtEnd.Size = new Size(160, 26);
            dtEnd.ValueChanged += (s, e) => { if (!suppressUi) Redraw(); };

            var btnNight = new Button();
            btnNight.Text = Loc.t("btn_night");
            btnNight.Location = new Point(258, y - 30);
            btnNight.Size = new Size(90, 56);
            btnNight.Click += (s, e) => {
                var d = dtStart.Value.Date;
                suppressUi = true;
                dtStart.Value = d.AddHours(22);
                dtEnd.Value = d.AddDays(1).AddHours(3);
                suppressUi = false;
                Redraw();
            };
            y += 34;

            var lblLay = new Label();
            lblLay.Text = Loc.t("lbl_suspects");
            lblLay.Location = new Point(10, y);
            lblLay.Size = new Size(200, 18);
            y += 20;

            clbLayers = new CheckedListBox();
            clbLayers.Location = new Point(10, y);
            clbLayers.Size = new Size(338, 76);
            clbLayers.CheckOnClick = true;
            clbLayers.ItemCheck += (s, e) => { this.BeginInvoke((Action)Redraw); };
            y += 84;

            // HTS ping-pong yumuşatma kontrolleri (0 = kapalı)
            var lblMerge = new Label();
            lblMerge.Text = Loc.t("lbl_merge");
            lblMerge.Location = new Point(10, y + 4);
            lblMerge.Size = new Size(170, 20);

            numMergeRadius = new NumericUpDown();
            numMergeRadius.Location = new Point(185, y);
            numMergeRadius.Size = new Size(75, 26);
            numMergeRadius.Minimum = 0;
            numMergeRadius.Maximum = 2000;
            numMergeRadius.Increment = 50;
            numMergeRadius.Value = 300;
            numMergeRadius.ValueChanged += (s, e) => Redraw();
            y += 30;

            var lblDwell = new Label();
            lblDwell.Text = Loc.t("lbl_dwell");
            lblDwell.Location = new Point(10, y + 4);
            lblDwell.Size = new Size(170, 20);

            numMinDwell = new NumericUpDown();
            numMinDwell.Location = new Point(185, y);
            numMinDwell.Size = new Size(75, 26);
            numMinDwell.Minimum = 0;
            numMinDwell.Maximum = 180;
            numMinDwell.Value = 8;
            numMinDwell.ValueChanged += (s, e) => Redraw();
            y += 32;

            // Gölge/ışık, aralığın BİTİŞ anındaki Güneş/Ay konumuna göre çizilir
            chkEventLight = new CheckBox();
            chkEventLight.Text = Loc.t("chk_event_light");
            chkEventLight.Location = new Point(10, y);
            chkEventLight.Size = new Size(338, 22);
            chkEventLight.CheckedChanged += (s, e) => {
                if (chkEventLight.Checked)
                {
                    Post(new { type = "set_light_time", data = new {
                        time = dtEnd.Value.ToString("yyyy-MM-ddTHH:mm:ss") } });
                    Post(new { type = "toggle_sunlight", data = new { enabled = true } });
                }
                else
                {
                    Post(new { type = "toggle_sunlight", data = new { enabled = false } });
                    Post(new { type = "set_light_time", data = new { time = (string)null } });
                }
            };
            y += 26;

            lblRouteInfo = new Label();
            lblRouteInfo.Text = "";
            lblRouteInfo.Location = new Point(10, y);
            lblRouteInfo.Size = new Size(338, 18);
            lblRouteInfo.ForeColor = Color.DimGray;
            y += 22;

            lvStops = new ListView();
            lvStops.Location = new Point(10, y);
            lvStops.Size = new Size(338, this.ClientSize.Height - y - 12);
            lvStops.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lvStops.View = View.Details;
            lvStops.FullRowSelect = true;
            lvStops.GridLines = true;
            lvStops.Font = new Font("Segoe UI", 8);
            lvStops.Columns.Add("#", 28);
            lvStops.Columns.Add("Katman", 56);
            lvStops.Columns.Add("Baz", 92);
            lvStops.Columns.Add(Loc.t("col_arrival"), 68);
            lvStops.Columns.Add(Loc.t("col_departure"), 68);
            lvStops.Columns.Add(Loc.t("col_duration"), 42);

            sidePanel.Controls.Add(btnRefresh);
            sidePanel.Controls.Add(lblDay);
            sidePanel.Controls.Add(cmbDay);
            sidePanel.Controls.Add(lblStart);
            sidePanel.Controls.Add(dtStart);
            sidePanel.Controls.Add(lblEnd);
            sidePanel.Controls.Add(dtEnd);
            sidePanel.Controls.Add(btnNight);
            sidePanel.Controls.Add(lblLay);
            sidePanel.Controls.Add(clbLayers);
            sidePanel.Controls.Add(lblMerge);
            sidePanel.Controls.Add(numMergeRadius);
            sidePanel.Controls.Add(lblDwell);
            sidePanel.Controls.Add(numMinDwell);
            sidePanel.Controls.Add(chkEventLight);
            sidePanel.Controls.Add(lblRouteInfo);
            sidePanel.Controls.Add(lvStops);

            var mainPanel = new Panel();
            mainPanel.Dock = DockStyle.Fill;
            mainPanel.Controls.Add(webView);

            this.Controls.Add(mainPanel);
            this.Controls.Add(sidePanel);
        }

        private async void RouteForm_Load(object sender, EventArgs e)
        {
            try
            {
                var env = await MainForm.CreateWebViewEnvironmentResilient();
                await webView.EnsureCoreWebView2Async(env);
                Program.IdentifyApp(webView.CoreWebView2);

                string htmlPath = Path.Combine(Application.StartupPath, "WebFiles", "index.html");
                if (!File.Exists(htmlPath))
                {
                    MessageBox.Show(Loc.t("status_index_notfound"), Loc.t("title_error"));
                    return;
                }

                webView.CoreWebView2.WebMessageReceived += WebView_WebMessageReceived;
                webView.Source = new Uri(htmlPath);

                // Harita 'mesaj dinleyici hazir' logunu gönderince başlarız; log kaçarsa
                // 3 sn sonra yedek tetik devreye girer
                readyFallback = new Timer();
                readyFallback.Interval = 3000;
                readyFallback.Tick += (s2, e2) => { readyFallback.Stop(); OnMapReady(); };
                readyFallback.Start();

                PopulateControls();
            }
            catch (Exception ex)
            {
                MessageBox.Show(Loc.t("msg_webview_fail") + ex.Message, Loc.t("title_error"));
            }
        }

        private void WebView_WebMessageReceived(object sender,
            Microsoft.Web.WebView2.Core.CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                dynamic data = JsonConvert.DeserializeObject(e.WebMessageAsJson);
                if (data != null && data.type == "log")
                {
                    string msg = (string)data.message;
                    if (msg != null && msg.Contains("dinleyici hazir")) OnMapReady();
                }
            }
            catch { }
        }

        private void OnMapReady()
        {
            if (initialSent) return;
            initialSent = true;
            mapReady = true;
            if (readyFallback != null) readyFallback.Stop();
            if (this.InvokeRequired) { this.BeginInvoke((Action)(() => { SendMapState(); Redraw(); })); }
            else { SendMapState(); Redraw(); }
        }

        private void Post(object msg)
        {
            try { webView.CoreWebView2.PostWebMessageAsJson(JsonConvert.SerializeObject(msg)); }
            catch { }
        }

        // Ana pencerenin harita durumunu uygula: stil + 3D arazi + abartma
        private void SendMapState()
        {
            if (!mapReady) return;
            Post(new { type = "change_map_style", data = new { index = snap.MapStyleIndex } });
            if (snap.TerrainEnabled)
                Post(new { type = "toggle_terrain", data = new { enabled = true, exaggeration = snap.Exaggeration } });
        }

        private void PopulateControls()
        {
            // Gün listesi: verideki tüm farklı tarihler
            var stamps = snap.Layers.SelectMany(l => l.Points)
                .Where(p => p.Timestamp != DateTime.MinValue)
                .Select(p => p.Timestamp).ToList();
            var days = stamps.Select(t => t.Date).Distinct().OrderBy(d => d).ToList();
            dataMin = stamps.Count > 0 ? stamps.Min() : DateTime.Today;
            dataMax = stamps.Count > 0 ? stamps.Max() : DateTime.Today.AddDays(1);

            var prevDay = cmbDay.SelectedItem as string;
            cmbDay.Items.Clear();
            cmbDay.Items.Add(Loc.t("all_days"));
            foreach (var d in days) cmbDay.Items.Add(d.ToString("dd.MM.yyyy"));
            int idx = prevDay != null ? cmbDay.Items.IndexOf(prevDay) : -1;

            var prevChecked = new HashSet<string>();
            for (int i = 0; i < clbLayers.Items.Count; i++)
                if (clbLayers.GetItemChecked(i)) prevChecked.Add(clbLayers.Items[i].ToString());
            clbLayers.Items.Clear();
            foreach (var l in snap.Layers)
                clbLayers.SetItemChecked(clbLayers.Items.Add(l.Name),
                    prevChecked.Count == 0 || prevChecked.Contains(l.Name));

            // Ön ayarı uygula (SelectedIndexChanged -> ApplyDayPreset -> Redraw)
            cmbDay.SelectedIndex = idx >= 0 ? idx : (cmbDay.Items.Count > 1 ? 1 : 0);
        }

        // Gün ön ayarı: seçilen günü 00:00-23:59 aralığı olarak tarih seçicilere yazar
        private void ApplyDayPreset()
        {
            if (cmbDay.SelectedIndex < 0) return;
            suppressUi = true;
            if (cmbDay.SelectedIndex == 0)
            {
                dtStart.Value = dataMin.Date;
                dtEnd.Value = dataMax.Date.AddDays(1).AddMinutes(-1);
            }
            else
            {
                DateTime d;
                if (DateTime.TryParseExact((string)cmbDay.SelectedItem, "dd.MM.yyyy", null,
                    System.Globalization.DateTimeStyles.None, out d))
                {
                    dtStart.Value = d;
                    dtEnd.Value = d.AddDays(1).AddMinutes(-1);
                }
            }
            suppressUi = false;
            Redraw();
        }

        private static double DistM(double lat1, double lng1, double lat2, double lng2)
        {
            double R = 6371000.0;
            double dLat = (lat2 - lat1) * Math.PI / 180;
            double dLng = (lng2 - lng1) * Math.PI / 180;
            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                       Math.Cos(lat1 * Math.PI / 180) * Math.Cos(lat2 * Math.PI / 180) *
                       Math.Sin(dLng / 2) * Math.Sin(dLng / 2);
            return R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        }

        // Kayıtları durağa indir:
        //  1) mergeRadiusM içindeki bazlar tek "bölge" sayılır (hücre el-değiştirme gürültüsü)
        //  2) ardışık aynı-bölge kayıtları tek durak olur
        //  3) A-B-A deseninde minDwellMin'den kısa B ziyareti A'ya yutulur (ping-pong bastırma)
        private List<RouteStop> ComputeStops(KmlLayer layer, DateTime start, DateTime end, double mergeRadiusM, double minDwellMin)
        {
            var pts = layer.Points
                .Where(p => p.Timestamp != DateTime.MinValue &&
                    p.Timestamp >= start && p.Timestamp <= end)
                .OrderBy(p => p.Timestamp).ToList();

            var canonLat = new List<double>();
            var canonLng = new List<double>();
            var canonName = new List<string>();

            var stops = new List<RouteStop>();
            RouteStop cur = null;
            foreach (var p in pts)
            {
                int k = -1;
                for (int i = 0; i < canonLat.Count; i++)
                {
                    if (DistM(p.Latitude, p.Longitude, canonLat[i], canonLng[i]) <= mergeRadiusM)
                    { k = i; break; }
                }
                if (k < 0)
                {
                    canonLat.Add(p.Latitude); canonLng.Add(p.Longitude);
                    canonName.Add(CleanName(p.Name));
                    k = canonLat.Count - 1;
                }

                if (cur != null && cur.Key == k)
                {
                    cur.Departure = p.Timestamp;
                    cur.Count++;
                }
                else
                {
                    cur = new RouteStop {
                        Key = k, Lat = canonLat[k], Lng = canonLng[k], Name = canonName[k],
                        Arrival = p.Timestamp, Departure = p.Timestamp, Count = 1
                    };
                    stops.Add(cur);
                }
            }

            if (minDwellMin > 0)
            {
                bool changed = true;
                while (changed)
                {
                    changed = false;
                    for (int i = 1; i < stops.Count - 1; i++)
                    {
                        if ((stops[i].Departure - stops[i].Arrival).TotalMinutes < minDwellMin &&
                            stops[i - 1].Key == stops[i + 1].Key)
                        {
                            stops[i - 1].Departure = stops[i + 1].Departure;
                            stops[i - 1].Count += stops[i].Count + stops[i + 1].Count;
                            stops.RemoveAt(i + 1);
                            stops.RemoveAt(i);
                            changed = true;
                            break;
                        }
                    }
                }
            }
            return stops;
        }

        // "12 opr:Avea(TIZ1209A) ADRES" -> "opr:Avea(TIZ1209A) ADRES" (baştaki sıra no atılır)
        private static string CleanName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            return Regex.Replace(name, @"^\d+\s+", "");
        }

        private static string FmtDur(TimeSpan ts)
        {
            if (ts.TotalMinutes < 1) return Loc.t("fmt_dur_lt1");
            if (ts.TotalHours >= 1) return Loc.tf("fmt_dur_hm", (int)ts.TotalHours, ts.Minutes);
            return Loc.tf("fmt_dur_m", ts.Minutes);
        }

        private void Redraw()
        {
            if (!mapReady) return;
            var start = dtStart.Value;
            var end = dtEnd.Value;
            if (end <= start)
            {
                lblRouteInfo.Text = Loc.t("route_invalid_range");
                lvStops.Items.Clear();
                Post(new { type = "draw_route", data = new { routes = new List<object>() } });
                return;
            }
            bool multiDay = start.Date != end.Date;
            string timeFmt = multiDay ? "dd.MM HH:mm" : "HH:mm";

            if (chkEventLight != null && chkEventLight.Checked)
                Post(new { type = "set_light_time", data = new {
                    time = end.ToString("yyyy-MM-ddTHH:mm:ss") } });

            double mergeR = (double)numMergeRadius.Value;
            double minDwell = (double)numMinDwell.Value;

            var routes = new List<object>();
            lvStops.BeginUpdate();
            lvStops.Items.Clear();
            int totalStops = 0, rawStops = 0;

            for (int i = 0; i < snap.Layers.Count && i < clbLayers.Items.Count; i++)
            {
                if (!clbLayers.GetItemChecked(i)) continue;
                var layer = snap.Layers[i];
                var stops = ComputeStops(layer, start, end, mergeR, minDwell);
                if (stops.Count == 0) continue;
                totalStops += stops.Count;
                rawStops += ComputeStops(layer, start, end, 0, 0).Count;

                string colorHex = string.Format("#{0:X2}{1:X2}{2:X2}",
                    layer.Color.R, layer.Color.G, layer.Color.B);

                routes.Add(new {
                    name = layer.Name,
                    color = colorHex,
                    stops = stops.Select(s => new {
                        lat = s.Lat, lng = s.Lng, name = s.Name,
                        arr = s.Arrival.ToString("yyyy-MM-ddTHH:mm:ss"),
                        dep = s.Departure.ToString("yyyy-MM-ddTHH:mm:ss"),
                        count = s.Count
                    }).ToList()
                });

                string shortLayer = layer.Name.Length > 10 ? layer.Name.Substring(0, 10) : layer.Name;
                for (int si = 0; si < stops.Count; si++)
                {
                    var s = stops[si];
                    var item = new ListViewItem((si + 1).ToString());
                    item.SubItems.Add(shortLayer);
                    item.SubItems.Add(s.Name);
                    item.SubItems.Add(s.Arrival.ToString(timeFmt));
                    item.SubItems.Add(s.Departure.ToString(timeFmt));
                    item.SubItems.Add(FmtDur(s.Departure - s.Arrival));
                    item.BackColor = Color.FromArgb(28, layer.Color.R, layer.Color.G, layer.Color.B);
                    item.ToolTipText = s.Name;
                    lvStops.Items.Add(item);
                }
            }
            lvStops.EndUpdate();

            lblRouteInfo.Text = Loc.tf("fmt_route_info", totalStops, rawStops, start, end);

            Post(new { type = "draw_route", data = new { routes = routes } });
        }
    }
}
