using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Windows.Forms;
using System.Xml.Linq;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json;

namespace MapsApp
{
    public class MainForm : Form
    {
        private WebView2 webView;
        private Panel controlPanel;
        private Panel layerListPanel;
        private Button btnAddLayer;
        private Button btnAddHts;
        private Label lblFileInfo;
        
        private GroupBox grpTime;
        private TrackBar timeSliderStart, timeSliderEnd;
        private Label lblTimeRange, lblTimeStart, lblTimeEnd, lblStepWin;
        private CheckBox chkTimeFilter;
        private NumericUpDown numTimeStep;
        private Button btnStepBack, btnStepFwd;
        private bool isUpdatingSliders = false;
        
        private GroupBox grpStyle;
        private Label lblColor;
        private Button btnColor;
        private NumericUpDown numWeight;
        private ComboBox cmbLineType;
        private TrackBar opacitySlider;
        private Label lblOpacityVal;
        private CheckBox chkArrowhead;
        private ComboBox cmbPinStyle;
        private CheckBox chkTerrain;
        private ComboBox cmbMapStyle;
        private CheckBox chkViewportFilter;
        private CheckBox chkAutoFrame;
        private TrackBar exaggerationSlider;
        private Label lblExaggeration;
        private CheckBox chkSunlight;
        private CheckBox chkAutoSectors;
        private CheckBox chkSectorsAll;
        private TrackBar sectorRadiusSlider;
        private Label lblSectorRadius;
        private CheckBox chkSectorTerrain;
        private NumericUpDown numAntennaH;
        private CheckBox chkSat3D;
        private CheckBox chkSatBuildings;
        private int sat3DPrevStyleIdx = 0;      // Uydu 3D öncesi harita stili
        private bool sat3DPrevTerrain = false;  // Uydu 3D öncesi 3D Arazi durumu
        private bool auto3dApplied = false;     // "3D'yi otomatik aç" yalnızca bir kez uygulansın
        private ComboBox cmbShadeTone;
        private TrackBar shadeDirSlider, shadeIntSlider;
        private Label lblShadeTone, lblShadeDir, lblShadeInt;
        private ToolStripStatusLabel lblLang;
        private ToolStripComboBox cmbLang;
        private int _pinCount = 0;
        static readonly string[] MapStyleKeys = {
            "style_osm", "style_opentopo", "style_esri_sat", "style_esri_street", "style_esri_topo",
            "style_esri_gray", "style_esri_natgeo", "style_carto_light", "style_carto_dark", "style_carto_voyager",
            "style_cyclosm", "style_osm_humanitarian", "style_wikimedia",
            "style_vector_liberty", "style_vector_bright", "style_vector_positron"
        };
        static readonly string[] LineTypeKeys = { "line_solid", "line_dashed", "line_dotted" };
        static readonly string[] PinStyleKeys = { "pin_circle", "pin_drop", "pin_numbered", "pin_clock" };
        static readonly string[] ShadeToneKeys = { "shade_brown", "shade_gray", "shade_coolblue" };
        
        private StatusStrip statusBar;
        private ToolStripStatusLabel lblStatus, lblPinCount, lblCoord;
        
        private List<KmlLayer> layers = new List<KmlLayer>();
        // Soluk profesyonel palet (adli rapor estetiği; parlak tonlar dikkat dağıtıyordu)
        private List<Color> layerColors = new List<Color> {
            Color.FromArgb(192, 70, 60),    // kiremit kırmızı
            Color.FromArgb(51, 104, 158),   // çelik mavi
            Color.FromArgb(69, 122, 87),    // orman yeşili
            Color.FromArgb(185, 138, 58),   // hardal
            Color.FromArgb(109, 92, 158),   // mor
            Color.FromArgb(163, 78, 104),   // bordo
            Color.FromArgb(62, 127, 127),   // petrol
            Color.FromArgb(138, 106, 79)    // kahve
        };
        private int colorIndex = 0;
        
        private DateTime minDate = DateTime.MaxValue;
        private DateTime maxDate = DateTime.MinValue;
        private bool isInitialized = false;
        
        public MainForm()
        {
            InitializeComponent();
            Loc.Changed += OnLanguageChanged;
            this.Load += MainForm_Load;
        }
        
        // ==================== UI BAŞLATMA ====================
        
        private void InitializeComponent()
        {
            // DPI'a göre ölçekle (Program.cs süreci DPI-aware yapıyor) — sabit-piksel
            // yerleşimin yüksek-DPI ekranda doğru boyutlanması için
            this.AutoScaleMode = AutoScaleMode.Dpi;
            this.AutoScaleDimensions = new SizeF(96f, 96f);
            Loc.Reg(this, "app_title");
            this.Size = new Size(1400, 900);
            this.MinimumSize = new Size(1000, 600);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.KeyPreview = true;
            
            webView = new WebView2();
            webView.Dock = DockStyle.Fill;
            
            controlPanel = new Panel();
            controlPanel.Width = 320;
            controlPanel.Dock = DockStyle.Right;
            controlPanel.Padding = new Padding(10);
            controlPanel.BackColor = Color.FromArgb(240, 240, 240);
            controlPanel.AutoScroll = true;
            
            int yPos = 8;
            int ctrlHeight = 28;
            int gap = 6;
            int fullWidth = 295;
            
            // --- Layer Yönetimi ---
            var grpLayers = new GroupBox();
            Loc.Reg(grpLayers, "grp_layers");
            grpLayers.Location = new Point(5, yPos);
            grpLayers.Size = new Size(fullWidth, 190);
            
            btnAddLayer = new Button();
            Loc.Reg(btnAddLayer, "btn_add_kml");
            btnAddLayer.Location = new Point(8, 20);
            btnAddLayer.Size = new Size((fullWidth - 26) / 2, 30);
            btnAddLayer.Click += BtnAddLayer_Click;

            btnAddHts = new Button();
            Loc.Reg(btnAddHts, "btn_add_hts");
            btnAddHts.Location = new Point(8 + (fullWidth - 26) / 2 + 4, 20);
            btnAddHts.Size = new Size((fullWidth - 26) / 2, 30);
            btnAddHts.Click += BtnAddHts_Click;

            layerListPanel = new Panel();
            layerListPanel.Location = new Point(8, 55);
            layerListPanel.Size = new Size(fullWidth - 22, 125);
            layerListPanel.AutoScroll = true;
            layerListPanel.BorderStyle = BorderStyle.FixedSingle;
            layerListPanel.BackColor = Color.White;
            
            grpLayers.Controls.Add(btnAddLayer);
            grpLayers.Controls.Add(btnAddHts);
            grpLayers.Controls.Add(layerListPanel);
            yPos += grpLayers.Height + gap;
            
            // --- Zaman Filtresi ---
            grpTime = new GroupBox();
            Loc.Reg(grpTime, "grp_time");
            grpTime.Location = new Point(5, yPos);
            grpTime.Size = new Size(fullWidth, 222);
            grpTime.Enabled = false;

            chkTimeFilter = new CheckBox();
            Loc.Reg(chkTimeFilter, "chk_time_filter");
            chkTimeFilter.Location = new Point(10, 20);
            chkTimeFilter.Size = new Size(fullWidth - 20, 22);
            chkTimeFilter.CheckedChanged += ChkTimeFilter_Changed;

            lblTimeRange = new Label();
            Loc.Reg(lblTimeRange, "lbl_time_range");
            lblTimeRange.Location = new Point(10, 44);
            lblTimeRange.Size = new Size(270, 14);
            lblTimeRange.Font = new Font("Segoe UI", 7);

            lblTimeStart = new Label();
            Loc.Reg(lblTimeStart, "lbl_time_start");
            lblTimeStart.Location = new Point(10, 62);
            lblTimeStart.Size = new Size(270, 14);
            lblTimeStart.Font = new Font("Segoe UI", 7);

            timeSliderStart = new TrackBar();
            timeSliderStart.Location = new Point(6, 78);
            timeSliderStart.Size = new Size(fullWidth - 20, 40);
            timeSliderStart.Minimum = 0;
            timeSliderStart.Maximum = 100;
            timeSliderStart.Value = 0;
            timeSliderStart.TickFrequency = 10;
            timeSliderStart.ValueChanged += TimeSlider_ValueChanged;

            lblTimeEnd = new Label();
            Loc.Reg(lblTimeEnd, "lbl_time_end");
            lblTimeEnd.Location = new Point(10, 120);
            lblTimeEnd.Size = new Size(270, 14);
            lblTimeEnd.Font = new Font("Segoe UI", 7);

            timeSliderEnd = new TrackBar();
            timeSliderEnd.Location = new Point(6, 136);
            timeSliderEnd.Size = new Size(fullWidth - 20, 40);
            timeSliderEnd.Minimum = 0;
            timeSliderEnd.Maximum = 100;
            timeSliderEnd.Value = 100;
            timeSliderEnd.TickFrequency = 10;
            timeSliderEnd.ValueChanged += TimeSlider_ValueChanged;

            // Pencereyi kaydırma: seçili aralığı genişliğini koruyarak adım adım ileri/geri taşı
            lblStepWin = new Label();
            Loc.Reg(lblStepWin, "lbl_step_win");
            lblStepWin.Location = new Point(10, 184);
            lblStepWin.Size = new Size(105, 22);
            lblStepWin.TextAlign = ContentAlignment.MiddleLeft;

            btnStepBack = new Button();
            Loc.Reg(btnStepBack, "btn_step_back");
            btnStepBack.Location = new Point(118, 182);
            btnStepBack.Size = new Size(34, 24);
            btnStepBack.Click += (s, e) => ShiftWindow(-(int)numTimeStep.Value);

            numTimeStep = new NumericUpDown();
            numTimeStep.Location = new Point(155, 183);
            numTimeStep.Size = new Size(58, 24);
            numTimeStep.Minimum = 1;
            numTimeStep.Maximum = 1440;
            numTimeStep.Value = 15;

            var lblStepUnit = new Label();
            Loc.Reg(lblStepUnit, "lbl_step_unit");
            lblStepUnit.Location = new Point(215, 184);
            lblStepUnit.Size = new Size(20, 22);
            lblStepUnit.TextAlign = ContentAlignment.MiddleLeft;

            btnStepFwd = new Button();
            Loc.Reg(btnStepFwd, "btn_step_fwd");
            btnStepFwd.Location = new Point(238, 182);
            btnStepFwd.Size = new Size(34, 24);
            btnStepFwd.Click += (s, e) => ShiftWindow((int)numTimeStep.Value);

            grpTime.Controls.Add(chkTimeFilter);
            grpTime.Controls.Add(lblTimeRange);
            grpTime.Controls.Add(lblTimeStart);
            grpTime.Controls.Add(timeSliderStart);
            grpTime.Controls.Add(lblTimeEnd);
            grpTime.Controls.Add(timeSliderEnd);
            grpTime.Controls.Add(lblStepWin);
            grpTime.Controls.Add(btnStepBack);
            grpTime.Controls.Add(numTimeStep);
            grpTime.Controls.Add(lblStepUnit);
            grpTime.Controls.Add(btnStepFwd);
            yPos += grpTime.Height + gap;
            
            // --- Çizim & Görünüm Stili ---
            grpStyle = new GroupBox();
            Loc.Reg(grpStyle, "grp_style");
            grpStyle.Location = new Point(5, yPos);
            grpStyle.Size = new Size(fullWidth, 200);
            
            int sy = 22;
            
            // Harita Stili
            var lblMapSt = new Label();
            Loc.Reg(lblMapSt, "lbl_map_style");
            lblMapSt.Location = new Point(10, sy);
            lblMapSt.Size = new Size(50, ctrlHeight);
            lblMapSt.TextAlign = ContentAlignment.MiddleLeft;
            
            cmbMapStyle = new ComboBox();
            cmbMapStyle.Location = new Point(65, sy);
            cmbMapStyle.Size = new Size(210, ctrlHeight);
            cmbMapStyle.DropDownStyle = ComboBoxStyle.DropDownList;
            PopulateCombo(cmbMapStyle, MapStyleKeys);
            cmbMapStyle.SelectedIndex = 0;
            cmbMapStyle.SelectedIndexChanged += CmbMapStyle_Changed;
            sy += ctrlHeight + gap + 4;
            
            // Renk (çizim için)
            var lblCol = new Label();
            Loc.Reg(lblCol, "lbl_color");
            lblCol.Location = new Point(10, sy);
            lblCol.Size = new Size(70, ctrlHeight);
            lblCol.TextAlign = ContentAlignment.MiddleLeft;
            
            btnColor = new Button();
            btnColor.Text = "";
            btnColor.BackColor = Color.FromArgb(255, 51, 0);
            btnColor.Location = new Point(85, sy);
            btnColor.Size = new Size(40, ctrlHeight);
            btnColor.Click += BtnColor_Click;
            
            lblColor = new Label();
            lblColor.Text = "#FF3300";
            lblColor.Location = new Point(130, sy);
            lblColor.Size = new Size(60, ctrlHeight);
            lblColor.TextAlign = ContentAlignment.MiddleLeft;
            sy += ctrlHeight + gap;
            
            // Kalınlık
            var lblW = new Label();
            Loc.Reg(lblW, "lbl_weight");
            lblW.Location = new Point(10, sy);
            lblW.Size = new Size(60, ctrlHeight);
            lblW.TextAlign = ContentAlignment.MiddleLeft;
            
            numWeight = new NumericUpDown();
            numWeight.Location = new Point(75, sy);
            numWeight.Size = new Size(60, ctrlHeight);
            numWeight.Minimum = 1;
            numWeight.Maximum = 20;
            numWeight.Value = 4;
            numWeight.ValueChanged += OnStyleChanged;
            sy += ctrlHeight + gap;
            
            // Çizgi tipi
            var lblType = new Label();
            Loc.Reg(lblType, "lbl_type");
            lblType.Location = new Point(10, sy);
            lblType.Size = new Size(35, ctrlHeight);
            lblType.TextAlign = ContentAlignment.MiddleLeft;
            
            cmbLineType = new ComboBox();
            cmbLineType.Location = new Point(50, sy);
            cmbLineType.Size = new Size(100, ctrlHeight);
            cmbLineType.DropDownStyle = ComboBoxStyle.DropDownList;
            PopulateCombo(cmbLineType, LineTypeKeys);
            cmbLineType.SelectedIndex = 0;
            cmbLineType.SelectedIndexChanged += OnStyleChanged;
            sy += ctrlHeight + gap;
            
            // Opaklık
            var lblOp = new Label();
            Loc.Reg(lblOp, "lbl_opacity");
            lblOp.Location = new Point(10, sy);
            lblOp.Size = new Size(55, ctrlHeight);
            lblOp.TextAlign = ContentAlignment.MiddleLeft;
            
            opacitySlider = new TrackBar();
            opacitySlider.Location = new Point(70, sy - 2);
            opacitySlider.Size = new Size(120, 30);
            opacitySlider.Minimum = 10;
            opacitySlider.Maximum = 100;
            opacitySlider.Value = 80;
            opacitySlider.TickFrequency = 10;
            opacitySlider.ValueChanged += OnStyleChanged;
            
            lblOpacityVal = new Label();
            lblOpacityVal.Text = "80%";
            lblOpacityVal.Location = new Point(195, sy);
            lblOpacityVal.Size = new Size(40, ctrlHeight);
            lblOpacityVal.TextAlign = ContentAlignment.MiddleLeft;
            sy += ctrlHeight + gap + 4;
            
            // Ok ucu + Pin Stili yan yana
            chkArrowhead = new CheckBox();
            Loc.Reg(chkArrowhead, "chk_arrowhead");
            chkArrowhead.Location = new Point(10, sy);
            chkArrowhead.Size = new Size(80, ctrlHeight);
            chkArrowhead.Checked = true;
            chkArrowhead.CheckedChanged += OnStyleChanged;
            
            var lblPinSt = new Label();
            Loc.Reg(lblPinSt, "lbl_pin_style");
            lblPinSt.Location = new Point(95, sy);
            lblPinSt.Size = new Size(30, ctrlHeight);
            lblPinSt.TextAlign = ContentAlignment.MiddleLeft;
            
            cmbPinStyle = new ComboBox();
            cmbPinStyle.Location = new Point(130, sy);
            cmbPinStyle.Size = new Size(120, ctrlHeight);
            cmbPinStyle.DropDownStyle = ComboBoxStyle.DropDownList;
            PopulateCombo(cmbPinStyle, PinStyleKeys);
            cmbPinStyle.SelectedIndex = 0;
            cmbPinStyle.SelectedIndexChanged += OnPinStyleChanged;
            sy += ctrlHeight + gap;
            
            // 3D Arazi + Viewport yan yana
            chkTerrain = new CheckBox();
            Loc.Reg(chkTerrain, "chk_terrain");
            chkTerrain.Location = new Point(10, sy);
            chkTerrain.Size = new Size(80, ctrlHeight);
            chkTerrain.Checked = false;
            chkTerrain.CheckedChanged += ChkTerrain_CheckedChanged;
            
            chkViewportFilter = new CheckBox();
            Loc.Reg(chkViewportFilter, "chk_viewport");
            chkViewportFilter.Location = new Point(95, sy);
            chkViewportFilter.Size = new Size(130, ctrlHeight);
            chkViewportFilter.Checked = false;
            chkViewportFilter.CheckedChanged += ChkViewportFilter_CheckedChanged;
            sy += ctrlHeight + gap;

            // Yeni veri/çizimde haritayı tüm pinlere göre otomatik çerçevele (varsayılan açık)
            chkAutoFrame = new CheckBox();
            Loc.Reg(chkAutoFrame, "chk_auto_frame");
            chkAutoFrame.Location = new Point(10, sy);
            chkAutoFrame.Size = new Size(fullWidth - 25, ctrlHeight);
            chkAutoFrame.Checked = true;
            chkAutoFrame.CheckedChanged += (s, e) => SendAutoFrameToggle(chkAutoFrame.Checked);
            sy += ctrlHeight + gap;

            // Arazi yükseklik abartma kaydırıcısı (yalnızca 3D Arazi açıkken anlamlı)
            lblExaggeration = new Label();
            lblExaggeration.Text = Loc.tf("fmt_exaggeration", 1.0);
            lblExaggeration.Location = new Point(10, sy + 4);
            lblExaggeration.Size = new Size(150, ctrlHeight);
            lblExaggeration.Enabled = false;

            exaggerationSlider = new TrackBar();
            exaggerationSlider.Location = new Point(160, sy - 2);
            exaggerationSlider.Size = new Size(fullWidth - 175, 40);
            exaggerationSlider.Minimum = 0;   // 0.0x (düz)
            exaggerationSlider.Maximum = 30;  // 3.0x
            exaggerationSlider.Value = 10;    // 1.0x = gerçek ölçek
            exaggerationSlider.TickFrequency = 5;
            exaggerationSlider.Enabled = false;
            exaggerationSlider.ValueChanged += ExaggerationSlider_ValueChanged;
            sy += 44;

            // Gerçek zamanlı astronomik ışık: gölge yönü Güneş'in (gece Ay'ın) o anki konumundan
            chkSunlight = new CheckBox();
            Loc.Reg(chkSunlight, "chk_sunlight");
            chkSunlight.Location = new Point(10, sy);
            chkSunlight.Size = new Size(fullWidth - 25, 22);
            chkSunlight.Checked = false;
            chkSunlight.CheckedChanged += ChkSunlight_CheckedChanged;
            sy += 26;

            // Sektör konileri: otomatik çizim + menzil (kırsalda kule menzili çok daha uzun)
            chkAutoSectors = new CheckBox();
            Loc.Reg(chkAutoSectors, "chk_auto_sectors");
            chkAutoSectors.Location = new Point(10, sy);
            chkAutoSectors.Size = new Size(fullWidth - 25, 22);
            chkAutoSectors.Checked = false;
            chkAutoSectors.CheckedChanged += (s, e) => {
                sectorRadiusSlider.Enabled = true;
                SendJs("toggle_auto_sectors", new { enabled = chkAutoSectors.Checked });
            };
            sy += 24;

            // Azimutu kayıtlı olmayan hücreler varsayılan olarak çizilmez (harita kapanmasın).
            // Bu kutu, onları da aday koni/daire olarak göstermeyi açar.
            chkSectorsAll = new CheckBox();
            Loc.Reg(chkSectorsAll, "chk_sectors_all");
            chkSectorsAll.Location = new Point(24, sy);
            chkSectorsAll.Size = new Size(fullWidth - 39, 22);
            chkSectorsAll.Checked = false;
            chkSectorsAll.CheckedChanged += (s, e) =>
                SendJs("toggle_sectors_all", new { enabled = chkSectorsAll.Checked });
            sy += 24;

            lblSectorRadius = new Label();
            lblSectorRadius.Text = Loc.tf("fmt_sector_range", 2.0);
            lblSectorRadius.Location = new Point(10, sy + 4);
            lblSectorRadius.Size = new Size(130, ctrlHeight);
            lblSectorRadius.TextAlign = ContentAlignment.MiddleLeft;

            sectorRadiusSlider = new TrackBar();
            sectorRadiusSlider.Location = new Point(140, sy - 2);
            sectorRadiusSlider.Size = new Size(fullWidth - 155, 40);
            sectorRadiusSlider.Minimum = 2;    // 0.2 km
            sectorRadiusSlider.Maximum = 200;  // 20 km
            sectorRadiusSlider.Value = 20;     // 2.0 km
            sectorRadiusSlider.TickFrequency = 20;
            sectorRadiusSlider.ValueChanged += (s, e) => {
                double km = sectorRadiusSlider.Value / 10.0;
                lblSectorRadius.Text = Loc.tf("fmt_sector_range", km);
                SendJs("set_sector_radius", new { meters = (int)(km * 1000) });
            };
            sy += 38;

            // Koniyi araziye göre kırp: tepenin arkasında kalan kısımlar düşer
            chkSectorTerrain = new CheckBox();
            Loc.Reg(chkSectorTerrain, "chk_sector_terrain");
            chkSectorTerrain.Location = new Point(10, sy);
            chkSectorTerrain.Size = new Size(fullWidth - 25, 22);
            chkSectorTerrain.Checked = false;
            chkSectorTerrain.CheckedChanged += (s, e) => {
                numAntennaH.Enabled = chkSectorTerrain.Checked;
                SendJs("toggle_sector_terrain", new { enabled = chkSectorTerrain.Checked });
            };
            sy += 26;

            var lblAntH = new Label();
            Loc.Reg(lblAntH, "lbl_antenna_h");
            lblAntH.Location = new Point(10, sy + 4);
            lblAntH.Size = new Size(110, ctrlHeight);
            lblAntH.TextAlign = ContentAlignment.MiddleLeft;

            numAntennaH = new NumericUpDown();
            numAntennaH.Location = new Point(125, sy);
            numAntennaH.Size = new Size(60, ctrlHeight);
            numAntennaH.Minimum = 2;
            numAntennaH.Maximum = 200;
            numAntennaH.Value = 30;
            numAntennaH.Enabled = false;
            numAntennaH.ValueChanged += (s, e) =>
                SendJs("set_sector_antenna", new { meters = (int)numAntennaH.Value });

            var lblAntUnit = new Label();
            Loc.Reg(lblAntUnit, "lbl_ant_unit");
            lblAntUnit.Location = new Point(190, sy + 4);
            lblAntUnit.Size = new Size(20, ctrlHeight);
            sy += ctrlHeight + gap;

            // Tek anahtarla gerçek bina görünümü: Esri Uydu + 3D Arazi; kapatınca öncekine döner
            chkSat3D = new CheckBox();
            Loc.Reg(chkSat3D, "chk_sat3d");
            chkSat3D.Location = new Point(10, sy);
            chkSat3D.Size = new Size(fullWidth - 25, 22);
            chkSat3D.Checked = false;
            chkSat3D.CheckedChanged += ChkSat3D_CheckedChanged;
            sy += 26;

            // Uydu/raster üstüne OSM bina extrusion'ları (kapsam OSM verisi kadardır)
            chkSatBuildings = new CheckBox();
            Loc.Reg(chkSatBuildings, "chk_sat_buildings");
            chkSatBuildings.Location = new Point(10, sy);
            chkSatBuildings.Size = new Size(fullWidth - 25, 22);
            chkSatBuildings.Checked = false;
            chkSatBuildings.CheckedChanged += (s, e) => SendSatBuildingsToggle(chkSatBuildings.Checked);
            sy += 26;

            // Manuel gölgeleme (Güneş/Ay ışığı kapalıyken geçerli)
            lblShadeTone = new Label();
            Loc.Reg(lblShadeTone, "lbl_shade_tone");
            lblShadeTone.Location = new Point(10, sy + 4);
            lblShadeTone.Size = new Size(80, ctrlHeight);
            lblShadeTone.TextAlign = ContentAlignment.MiddleLeft;

            cmbShadeTone = new ComboBox();
            cmbShadeTone.Location = new Point(95, sy);
            cmbShadeTone.Size = new Size(130, ctrlHeight);
            cmbShadeTone.DropDownStyle = ComboBoxStyle.DropDownList;
            PopulateCombo(cmbShadeTone, ShadeToneKeys);
            cmbShadeTone.SelectedIndex = 0;
            cmbShadeTone.SelectedIndexChanged += (s, e) => SendHillshadeStyle();
            sy += ctrlHeight + gap;

            lblShadeDir = new Label();
            lblShadeDir.Text = Loc.tf("fmt_light_dir", 335);
            lblShadeDir.Location = new Point(10, sy + 4);
            lblShadeDir.Size = new Size(100, ctrlHeight);
            lblShadeDir.TextAlign = ContentAlignment.MiddleLeft;

            shadeDirSlider = new TrackBar();
            shadeDirSlider.Location = new Point(115, sy - 2);
            shadeDirSlider.Size = new Size(fullWidth - 130, 40);
            shadeDirSlider.Minimum = 0;
            shadeDirSlider.Maximum = 359;
            shadeDirSlider.Value = 335;
            shadeDirSlider.TickFrequency = 45;
            shadeDirSlider.ValueChanged += (s, e) => {
                lblShadeDir.Text = Loc.tf("fmt_light_dir", shadeDirSlider.Value);
                SendHillshadeStyle();
            };
            sy += 38;

            lblShadeInt = new Label();
            lblShadeInt.Text = Loc.tf("fmt_shadow_int", 50);
            lblShadeInt.Location = new Point(10, sy + 4);
            lblShadeInt.Size = new Size(100, ctrlHeight);
            lblShadeInt.TextAlign = ContentAlignment.MiddleLeft;

            shadeIntSlider = new TrackBar();
            shadeIntSlider.Location = new Point(115, sy - 2);
            shadeIntSlider.Size = new Size(fullWidth - 130, 40);
            shadeIntSlider.Minimum = 5;
            shadeIntSlider.Maximum = 100;
            shadeIntSlider.Value = 50;
            shadeIntSlider.TickFrequency = 10;
            shadeIntSlider.ValueChanged += (s, e) => {
                lblShadeInt.Text = Loc.tf("fmt_shadow_int", shadeIntSlider.Value);
                SendHillshadeStyle();
            };
            sy += 38;

            var btnRoute = new Button();
            Loc.Reg(btnRoute, "btn_route");
            btnRoute.Location = new Point(10, sy);
            btnRoute.Size = new Size(fullWidth - 25, 30);
            btnRoute.Click += BtnRoute_Click;

            grpStyle.Controls.Add(lblMapSt);
            grpStyle.Controls.Add(cmbMapStyle);
            grpStyle.Controls.Add(lblCol);
            grpStyle.Controls.Add(btnColor);
            grpStyle.Controls.Add(lblColor);
            grpStyle.Controls.Add(lblW);
            grpStyle.Controls.Add(numWeight);
            grpStyle.Controls.Add(lblType);
            grpStyle.Controls.Add(cmbLineType);
            grpStyle.Controls.Add(lblOp);
            grpStyle.Controls.Add(opacitySlider);
            grpStyle.Controls.Add(lblOpacityVal);
            grpStyle.Controls.Add(chkArrowhead);
            grpStyle.Controls.Add(lblPinSt);
            grpStyle.Controls.Add(cmbPinStyle);
            grpStyle.Controls.Add(chkTerrain);
            grpStyle.Controls.Add(chkViewportFilter);
            grpStyle.Controls.Add(chkAutoFrame);
            grpStyle.Controls.Add(lblExaggeration);
            grpStyle.Controls.Add(exaggerationSlider);
            grpStyle.Controls.Add(chkSunlight);
            grpStyle.Controls.Add(chkAutoSectors);
            grpStyle.Controls.Add(chkSectorsAll);
            grpStyle.Controls.Add(lblSectorRadius);
            grpStyle.Controls.Add(sectorRadiusSlider);
            grpStyle.Controls.Add(chkSectorTerrain);
            grpStyle.Controls.Add(lblAntH);
            grpStyle.Controls.Add(numAntennaH);
            grpStyle.Controls.Add(lblAntUnit);
            grpStyle.Controls.Add(chkSat3D);
            grpStyle.Controls.Add(chkSatBuildings);
            grpStyle.Controls.Add(lblShadeTone);
            grpStyle.Controls.Add(cmbShadeTone);
            grpStyle.Controls.Add(lblShadeDir);
            grpStyle.Controls.Add(shadeDirSlider);
            grpStyle.Controls.Add(lblShadeInt);
            grpStyle.Controls.Add(shadeIntSlider);
            grpStyle.Controls.Add(btnRoute);
            grpStyle.Height = sy + 42;
            yPos += grpStyle.Height + gap;
            
            // Paneli doldur
            controlPanel.Controls.Add(grpLayers);
            controlPanel.Controls.Add(grpTime);
            controlPanel.Controls.Add(grpStyle);
            
            // Status bar
            statusBar = new StatusStrip();
            lblStatus = new ToolStripStatusLabel(Loc.t("status_ready"));
            lblPinCount = new ToolStripStatusLabel(Loc.tf("fmt_pin_count", 0));
            lblCoord = new ToolStripStatusLabel("");
            lblStatus.Spring = true;
            lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            statusBar.Items.Add(lblStatus);
            statusBar.Items.Add(lblPinCount);
            statusBar.Items.Add(lblCoord);
            lblLang = new ToolStripStatusLabel(Loc.t("lang_label"));
            cmbLang = new ToolStripComboBox();
            cmbLang.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbLang.Width = 90;
            cmbLang.Items.AddRange(new object[] { Loc.t("lang_tr"), Loc.t("lang_en") });
            cmbLang.SelectedIndex = (int)Loc.Current;
            cmbLang.SelectedIndexChanged += CmbLang_Changed;
            statusBar.Items.Add(lblLang);
            statusBar.Items.Add(cmbLang);
            
            var mainPanel = new Panel();
            mainPanel.Dock = DockStyle.Fill;
            mainPanel.Controls.Add(webView);
            
            this.Controls.Add(mainPanel);
            this.Controls.Add(controlPanel);
            this.Controls.Add(statusBar);
        }

        // ==================== i18N YARDIMCILARI ====================

        private static void PopulateCombo(ComboBox cmb, string[] keys)
        {
            cmb.Items.Clear();
            foreach (var k in keys) cmb.Items.Add(Loc.t(k));
        }

        private static void RepopComboInPlace(ComboBox cmb, string[] keys)
        {
            int idx = cmb.SelectedIndex;
            for (int i = 0; i < keys.Length && i < cmb.Items.Count; i++)
                cmb.Items[i] = Loc.t(keys[i]);
            cmb.SelectedIndex = idx;
            cmb.Invalidate();
        }

        private void RepopCombos()
        {
            RepopComboInPlace(cmbMapStyle, MapStyleKeys);
            RepopComboInPlace(cmbLineType, LineTypeKeys);
            RepopComboInPlace(cmbPinStyle, PinStyleKeys);
            RepopComboInPlace(cmbShadeTone, ShadeToneKeys);
        }

        private void SetPinCount(int total)
        {
            _pinCount = total;
            lblPinCount.Text = Loc.tf("fmt_pin_count", total);
        }

        private void CmbLang_Changed(object sender, EventArgs e)
        {
            Loc.SetLang((Loc.Lang)cmbLang.SelectedIndex);
        }

        private void OnLanguageChanged()
        {
            RepopCombos();
            try { RefreshLayerPanel(); } catch { }
            lblStatus.Text = Loc.t("status_ready");
            lblPinCount.Text = Loc.tf("fmt_pin_count", _pinCount);
            SendLanguageToJs();
        }

        private void SendLanguageToJs()
        {
            SendJs("set_language", new { lang = Loc.Current == Loc.Lang.EN ? "en" : "tr" });
        }

        // ==================== WEBVIEW BAŞLATMA ====================
        
        // WebView2 ortamını dayanıklı biçimde oluştur: varsayılan klasör bayat kilit
        // yüzünden "resource in use" (0x800700AA) verirse benzersiz yedek klasörle yeniden dene.
        // Bu, önceki ani kapanışların uygulamayı bir daha açılmaz hale getirmesini önler.
        public static async System.Threading.Tasks.Task<Microsoft.Web.WebView2.Core.CoreWebView2Environment>
            CreateWebViewEnvironmentResilient()
        {
            string baseDir = Path.Combine(Application.StartupPath, "WebView2Data");
            bool firstFailed = false;
            try
            {
                return await Microsoft.Web.WebView2.Core.CoreWebView2Environment.CreateAsync(null, baseDir);
            }
            catch
            {
                firstFailed = true;   // C# 5: catch içinde await yok, işi dışarı taşı
            }

            // Bayat kilitli klasörü yeniden adlandırıp temiz benzersiz klasörle dene
            if (firstFailed)
            {
                try
                {
                    if (Directory.Exists(baseDir))
                        Directory.Move(baseDir, baseDir + "._old_" + DateTime.Now.ToString("yyyyMMddHHmmss"));
                }
                catch { }
            }
            string altDir = Path.Combine(Application.StartupPath,
                "WebView2Data_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            return await Microsoft.Web.WebView2.Core.CoreWebView2Environment.CreateAsync(null, altDir);
        }

        private async void MainForm_Load(object sender, EventArgs e)
        {
            try
            {
                lblStatus.Text = Loc.t("status_webview_starting");
                var env = await CreateWebViewEnvironmentResilient();
                await webView.EnsureCoreWebView2Async(env);
                
                string htmlPath = Path.Combine(Application.StartupPath, "WebFiles", "index.html");
                if (!File.Exists(htmlPath))
                {
                    lblStatus.Text = Loc.t("status_index_notfound");
                    return;
                }
                
                webView.Source = new Uri(htmlPath);
                webView.CoreWebView2.NavigationCompleted += (s, args) =>
                {
                    isInitialized = args.IsSuccess;
                    lblStatus.Text = args.IsSuccess ? Loc.t("status_map_ready") : Loc.t("status_load_error");
                    if (args.IsSuccess) SendLanguageToJs();
                };
                webView.CoreWebView2.WebMessageReceived += WebView_WebMessageReceived;
            }
            catch (Exception ex)
            {
                lblStatus.Text = Loc.t("status_error") + ex.Message;
                MessageBox.Show(Loc.t("msg_webview_fail") + ex.Message, Loc.t("title_error"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        
        // ==================== HTS (XLSX) İÇE AKTARMA ====================

        private void BtnAddHts_Click(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Title = Loc.t("dlg_hts_title");
                ofd.Filter = Loc.t("dlg_hts_filter");
                ofd.Multiselect = true;
                if (ofd.ShowDialog() != DialogResult.OK) return;
                foreach (var f in ofd.FileNames) AddHtsLayer(f);
            }
        }

        private void AddHtsLayer(string filePath)
        {
            try
            {
                lblStatus.Text = Loc.t("status_hts_reading") + Path.GetFileName(filePath);
                Cursor = Cursors.WaitCursor;
                Application.DoEvents();

                string idxDb = HtsImporter.DefaultIndexDbPath();
                bool haveIdx = File.Exists(idxDb);

                var res = HtsImporter.Import(filePath, haveIdx ? idxDb : null);

                if (res.Points.Count == 0)
                {
                    Cursor = Cursors.Default;
                    string extra = haveIdx ? "" : Loc.tf("msg_idxdb_extra", idxDb);
                    MessageBox.Show(Loc.t("msg_no_base_record") + Path.GetFileName(filePath) + extra, Loc.t("title_info"));
                    return;
                }

                var layer = new KmlLayer();
                layer.Name = (res.SubscriberNumber.Length > 0 ? res.SubscriberNumber + " · " : "") +
                             Path.GetFileNameWithoutExtension(filePath);
                layer.FilePath = filePath;
                layer.Points = res.Points;
                layer.Color = layerColors[colorIndex % layerColors.Count];
                colorIndex++;

                layers.Add(layer);
                UpdateTimeRange();
                RefreshLayerPanel();
                SendAllLayersToMap();

                lblStatus.Text = res.Summary();
                Cursor = Cursors.Default;

                if (res.NoLocation > 0 && !haveIdx)
                    MessageBox.Show(Loc.tf("msg_no_location", res.NoLocation) + "\n\n" + Loc.t("msg_idxdb_needed") + Loc.t("msg_build_index"), Loc.t("title_warning"),
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                Cursor = Cursors.Default;
                lblStatus.Text = Loc.t("status_hts_error") + ex.Message;
                MessageBox.Show(Loc.t("msg_hts_fail") + ex.Message, Loc.t("title_error"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ==================== LAYER YÖNETİMİ ====================

        private void BtnAddLayer_Click(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Title = Loc.t("dlg_kml_title");
                ofd.Filter = Loc.t("dlg_kml_filter");
                ofd.Multiselect = true;
                
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    foreach (string filePath in ofd.FileNames)
                    {
                        AddLayer(filePath);
                    }
                }
            }
        }
        
        private void AddLayer(string filePath)
        {
            try
            {
                lblStatus.Text = Loc.t("status_loading") + Path.GetFileName(filePath);
                Cursor = Cursors.WaitCursor;
                Application.DoEvents();
                
                string kmlContent;
                if (Path.GetExtension(filePath).ToLower() == ".kmz")
                {
                    kmlContent = ExtractKmlFromKmz(filePath);
                    if (kmlContent == null)
                    {
                        MessageBox.Show(Loc.t("msg_no_kml_in_kmz") + Path.GetFileName(filePath), Loc.t("title_error"));
                        return;
                    }
                }
                else
                {
                    kmlContent = File.ReadAllText(filePath);
                }
                
                var points = ParseKmlPoints(kmlContent);
                if (points.Count == 0)
                {
                    MessageBox.Show(Loc.t("msg_no_pins") + Path.GetFileName(filePath), Loc.t("title_info"));
                    return;
                }
                
                // Yeni layer oluştur
                var layer = new KmlLayer();
                layer.Name = Path.GetFileName(filePath);
                layer.FilePath = filePath;
                layer.Points = points;
                layer.Color = layerColors[colorIndex % layerColors.Count];
                colorIndex++;
                
                layers.Add(layer);
                
                // Zaman aralığını güncelle
                UpdateTimeRange();
                
                // UI'ı ve haritayı güncelle
                RefreshLayerPanel();
                SendAllLayersToMap();
                
                lblStatus.Text = string.Format("{0} eklendi ({1} pin)", layer.Name, points.Count);
                Cursor = Cursors.Default;
            }
            catch (Exception ex)
            {
                Cursor = Cursors.Default;
                lblStatus.Text = Loc.t("status_error") + ex.Message;
            }
        }
        
        private void RemoveLayer(KmlLayer layer)
        {
            layers.Remove(layer);
            UpdateTimeRange();
            RefreshLayerPanel();
            SendAllLayersToMap();
            lblStatus.Text = layer.Name + Loc.t("status_removed");
        }
        
        private void RefreshLayerPanel()
        {
            layerListPanel.Controls.Clear();
            int ly = 4;
            
            foreach (var layer in layers)
            {
                var row = new Panel();
                row.Location = new Point(2, ly);
                row.Size = new Size(layerListPanel.Width - 6, 36);
                row.Tag = layer;
                
                // Renk butonu
                var btnC = new Button();
                btnC.BackColor = layer.Color;
                btnC.Size = new Size(28, 28);
                btnC.Location = new Point(4, 4);
                btnC.FlatStyle = FlatStyle.Flat;
                btnC.Click += (s, e) => {
                    using (var cd = new ColorDialog() { Color = layer.Color, FullOpen = true })
                    {
                        if (cd.ShowDialog() == DialogResult.OK)
                        {
                            layer.Color = cd.Color;
                            btnC.BackColor = cd.Color;
                            SendAllLayersToMap();
                        }
                    }
                };
                
                // Görünürlük checkbox
                var chkVis = new CheckBox();
                chkVis.Checked = layer.Visible;
                chkVis.Size = new Size(18, 18);
                chkVis.Location = new Point(38, 9);
                chkVis.CheckedChanged += (s, e) => {
                    layer.Visible = chkVis.Checked;
                    SendAllLayersToMap();
                };
                
                // İsim
                var lblName = new Label();
                lblName.Text = layer.Name.Length > 16
                    ? layer.Name.Substring(0, 13) + "..."
                    : layer.Name;
                lblName.Location = new Point(60, 7);
                lblName.Size = new Size(112, 20);
                lblName.Font = new Font("Segoe UI", 8);
                lblName.TextAlign = ContentAlignment.MiddleLeft;

                // Pin sayısı
                var lblCnt = new Label();
                lblCnt.Text = layer.Points.Count.ToString();
                lblCnt.Location = new Point(60, 22);
                lblCnt.Size = new Size(80, 12);
                lblCnt.Font = new Font("Segoe UI", 7);
                lblCnt.ForeColor = Color.Gray;

                // Simge seçici (Damla Pin modunda katman bazında uygulanır)
                var cmbIcon = new ComboBox();
                cmbIcon.DropDownStyle = ComboBoxStyle.DropDownList;
                cmbIcon.Items.AddRange(new string[] { Loc.t("icon_drop"), Loc.t("icon_phone"), Loc.t("icon_base") });
                cmbIcon.Location = new Point(row.Width - 110, 6);
                cmbIcon.Size = new Size(74, 24);
                cmbIcon.Font = new Font("Segoe UI", 8);
                var iconKeys = new string[] { "damla", "telefon", "baz" };
                int iconIdx = Array.IndexOf(iconKeys, layer.IconType);
                cmbIcon.SelectedIndex = iconIdx < 0 ? 0 : iconIdx;
                var capIconLayer = layer;
                cmbIcon.SelectedIndexChanged += (s, e) => {
                    capIconLayer.IconType = iconKeys[cmbIcon.SelectedIndex];
                    SendAllLayersToMap();
                };

                // Sil butonu
                var btnDel = new Button();
                btnDel.Text = "✕";
                btnDel.Size = new Size(24, 24);
                btnDel.Location = new Point(row.Width - 30, 6);
                btnDel.FlatStyle = FlatStyle.Flat;
                btnDel.ForeColor = Color.Red;
                btnDel.Font = new Font("Segoe UI", 8, FontStyle.Bold);
                var capLayer = layer;
                btnDel.Click += (s, e) => RemoveLayer(capLayer);
                
                row.Controls.Add(btnC);
                row.Controls.Add(chkVis);
                row.Controls.Add(lblName);
                row.Controls.Add(lblCnt);
                row.Controls.Add(cmbIcon);
                row.Controls.Add(btnDel);
                
                layerListPanel.Controls.Add(row);
                ly += 38;
            }
        }
        
        private void UpdateTimeRange()
        {
            var allPoints = layers.Where(l => l.Visible).SelectMany(l => l.Points).ToList();
            var pointsWithTime = allPoints.Where(p => p.Timestamp != DateTime.MinValue).ToList();
            
            if (pointsWithTime.Count > 0)
            {
                minDate = pointsWithTime.Min(p => p.Timestamp);
                maxDate = pointsWithTime.Max(p => p.Timestamp);

                // Slider çözünürlüğünü dakikaya sabitle: 1 birim = 1 dakika.
                // Böylece SliderToDate dakika-hassas olur ve pencere kaydırma butonu
                // 15 dk gibi küçük adımları temsil edebilir (100 birimlik kaba slider yetmezdi).
                int totalMin = Math.Max(1, (int)Math.Round((maxDate - minDate).TotalMinutes));
                isUpdatingSliders = true;
                timeSliderStart.Maximum = totalMin;
                timeSliderEnd.Maximum = totalMin;
                timeSliderStart.Value = 0;
                timeSliderEnd.Value = totalMin;
                timeSliderStart.TickFrequency = Math.Max(1, totalMin / 20);
                timeSliderEnd.TickFrequency = Math.Max(1, totalMin / 20);
                isUpdatingSliders = false;

                grpTime.Enabled = true;
                lblTimeRange.Text = Loc.tf("fmt_time_range", minDate, maxDate);
                UpdateTimeLabels();
                chkTimeFilter.Enabled = true;
            }
            else
            {
                grpTime.Enabled = false;
                chkTimeFilter.Checked = false;
                chkTimeFilter.Enabled = false;
            }
        }
        
        // ==================== ZAMAN FİLTRESİ ====================
        
        private void ChkTimeFilter_Changed(object sender, EventArgs e)
        {
            if (!isInitialized) return;
            SendFilteredPoints();
            SyncLightTimeToFilter();
        }
        
        private void TimeSlider_ValueChanged(object sender, EventArgs e)
        {
            if (isUpdatingSliders) return;

            // Başlangıç bitişi geçemez, bitiş başlangıcın gerisine düşemez
            isUpdatingSliders = true;
            if (sender == timeSliderStart && timeSliderStart.Value > timeSliderEnd.Value)
                timeSliderEnd.Value = timeSliderStart.Value;
            else if (sender == timeSliderEnd && timeSliderEnd.Value < timeSliderStart.Value)
                timeSliderStart.Value = timeSliderEnd.Value;
            isUpdatingSliders = false;

            UpdateTimeLabels();

            if (!isInitialized) return;
            if (chkTimeFilter.Checked)
            {
                SendFilteredPoints();
                SyncLightTimeToFilter();
            }
        }

        private DateTime SliderToDate(TrackBar slider)
        {
            double ratio = (double)slider.Value / slider.Maximum;
            return minDate.AddMilliseconds((maxDate - minDate).TotalMilliseconds * ratio);
        }

        // Seçili zaman penceresini GENİŞLİĞİNİ KORUYARAK deltaMinutes kadar kaydır.
        // Slider birimi = dakika olduğundan (UpdateTimeRange), delta doğrudan birimdir.
        private void ShiftWindow(int deltaMinutes)
        {
            if (minDate == DateTime.MaxValue) return;

            // Kaydırma anlamlı olsun diye zaman filtresini otomatik aç
            if (!chkTimeFilter.Checked) chkTimeFilter.Checked = true;

            int max = timeSliderEnd.Maximum;
            int width = timeSliderEnd.Value - timeSliderStart.Value;
            int newStart = timeSliderStart.Value + deltaMinutes;
            int newEnd = timeSliderEnd.Value + deltaMinutes;

            // Kenara çarpınca genişliği koruyarak sınıra yasla
            if (newStart < 0) { newStart = 0; newEnd = width; }
            if (newEnd > max) { newEnd = max; newStart = max - width; }
            if (newStart < 0) newStart = 0;

            isUpdatingSliders = true;
            timeSliderStart.Value = newStart;
            timeSliderEnd.Value = newEnd;
            isUpdatingSliders = false;

            UpdateTimeLabels();
            if (chkTimeFilter.Checked)
            {
                SendFilteredPoints();
                SyncLightTimeToFilter();
            }
        }

        private void UpdateTimeLabels()
        {
            if (minDate == DateTime.MaxValue || maxDate == DateTime.MinValue) return;
            lblTimeStart.Text = Loc.tf("fmt_time_start", SliderToDate(timeSliderStart));
            lblTimeEnd.Text = Loc.tf("fmt_time_end", SliderToDate(timeSliderEnd));
        }

        private void SendFilteredPoints()
        {
            if (!isInitialized) return;

            bool filterOn = chkTimeFilter.Checked && minDate != DateTime.MaxValue;
            var startThreshold = filterOn ? SliderToDate(timeSliderStart) : DateTime.MinValue;
            var endThreshold = filterOn ? SliderToDate(timeSliderEnd) : DateTime.MaxValue;

            Func<GeoPoint, bool> keep = p => !filterOn || p.Timestamp == DateTime.MinValue ||
                (p.Timestamp >= startThreshold && p.Timestamp <= endThreshold);

            try
            {
                int total = 0;
                var layersData = new List<object>();
                foreach (var layer in layers)
                {
                    var pointsData = layer.Points.Where(keep).Select(p => new
                    {
                        lat = p.Latitude, lng = p.Longitude,
                        name = p.Name, desc = p.Description,
                        timestamp = p.Timestamp != DateTime.MinValue
                            ? p.Timestamp.ToString("yyyy-MM-ddTHH:mm:ss") : null,
                        altitude = p.Altitude,
                        az = p.Azimuth, cand = p.CandidateAzimuths
                    }).ToList();

                    if (layer.Visible) total += pointsData.Count;

                    layersData.Add(new
                    {
                        id = layer.Id,
                        name = layer.Name,
                        color = string.Format("#{0:X2}{1:X2}{2:X2}",
                            layer.Color.R, layer.Color.G, layer.Color.B),
                        visible = layer.Visible,
                        icon = layer.IconType,
                        points = pointsData
                    });
                }

                var msg = new { type = "load_layers", data = layersData };
                webView.CoreWebView2.PostWebMessageAsJson(JsonConvert.SerializeObject(msg));
                SetPinCount(total);
            }
            catch (Exception ex)
            {
                lblStatus.Text = Loc.t("status_send_error") + ex.Message;
            }
        }
        
        // ==================== JS İLETİŞİM ====================
        
        private void SendAllLayersToMap()
        {
            if (!isInitialized) return;
            
            try
            {
                var layersData = new List<object>();
                foreach (var layer in layers)
                {
                    var pointsData = new List<object>();
                    foreach (var p in layer.Points)
                    {
                        pointsData.Add(new
                        {
                            lat = p.Latitude, lng = p.Longitude,
                            name = p.Name, desc = p.Description,
                            timestamp = p.Timestamp != DateTime.MinValue
                                ? p.Timestamp.ToString("yyyy-MM-ddTHH:mm:ss") : null,
                            altitude = p.Altitude,
                            az = p.Azimuth, cand = p.CandidateAzimuths
                        });
                    }
                    
                    layersData.Add(new
                    {
                        id = layer.Id,
                        name = layer.Name,
                        color = string.Format("#{0:X2}{1:X2}{2:X2}",
                            layer.Color.R, layer.Color.G, layer.Color.B),
                        visible = layer.Visible,
                        icon = layer.IconType,
                        points = pointsData
                    });
                }
                
                var msg = new { type = "load_layers", data = layersData };
                webView.CoreWebView2.PostWebMessageAsJson(JsonConvert.SerializeObject(msg));
                
                int total = layers.Where(l => l.Visible).Sum(l => l.Points.Count);
                SetPinCount(total);
                
                if (chkTimeFilter.Checked) SendFilteredPoints();
            }
            catch (Exception ex)
            {
                lblStatus.Text = Loc.t("status_send_error") + ex.Message;
            }
        }
        
        private void SendStyleToMap(object style)
        {
            if (!isInitialized) return;
            try
            {
                var msg = new { type = "update_style", data = style };
                webView.CoreWebView2.PostWebMessageAsJson(JsonConvert.SerializeObject(msg));
            }
            catch { }
        }
        
        private void SendPinStyleToMap(object pinStyle)
        {
            if (!isInitialized) return;
            try
            {
                var msg = new { type = "update_pin_style", data = pinStyle };
                webView.CoreWebView2.PostWebMessageAsJson(JsonConvert.SerializeObject(msg));
            }
            catch { }
        }
        
        private void SendTerrainToggle(bool enabled)
        {
            if (!isInitialized) return;
            try
            {
                var msg = new { type = "toggle_terrain", data = new {
                    enabled = enabled,
                    exaggeration = exaggerationSlider.Value / 10.0
                } };
                webView.CoreWebView2.PostWebMessageAsJson(JsonConvert.SerializeObject(msg));
            }
            catch { }
        }

        private void SendTerrainExaggeration(double exaggeration)
        {
            if (!isInitialized) return;
            try
            {
                var msg = new { type = "set_terrain_exaggeration", data = new { exaggeration = exaggeration } };
                webView.CoreWebView2.PostWebMessageAsJson(JsonConvert.SerializeObject(msg));
            }
            catch { }
        }

        /// <summary>Haritaya tipli mesaj gönderir (tek satırlık kısayol).</summary>
        private void SendJs(string type, object data)
        {
            if (!isInitialized) return;
            try
            {
                var msg = new { type = type, data = data };
                webView.CoreWebView2.PostWebMessageAsJson(JsonConvert.SerializeObject(msg));
            }
            catch { }
        }

        private void SendAutoFrameToggle(bool enabled)
        {
            if (!isInitialized) return;
            try
            {
                var msg = new { type = "toggle_auto_frame", data = new { enabled = enabled } };
                webView.CoreWebView2.PostWebMessageAsJson(JsonConvert.SerializeObject(msg));
            }
            catch { }
        }

        private void SendSatBuildingsToggle(bool enabled)
        {
            if (!isInitialized) return;
            try
            {
                var msg = new { type = "toggle_sat_buildings", data = new { enabled = enabled } };
                webView.CoreWebView2.PostWebMessageAsJson(JsonConvert.SerializeObject(msg));
            }
            catch { }
        }

        private void SendSunlightToggle(bool enabled)
        {
            if (!isInitialized) return;
            try
            {
                var msg = new { type = "toggle_sunlight", data = new { enabled = enabled } };
                webView.CoreWebView2.PostWebMessageAsJson(JsonConvert.SerializeObject(msg));
            }
            catch { }
        }

        // Manuel gölgeleme ayarları (Güneş/Ay ışığı kapalıyken haritada uygulanır)
        private void SendHillshadeStyle()
        {
            if (!isInitialized) return;
            try
            {
                string[] tones = { "kahve", "gri", "mavi" };
                int ti = Math.Max(0, Math.Min(cmbShadeTone.SelectedIndex, tones.Length - 1));
                var msg = new { type = "set_hillshade_style", data = new {
                    tone = tones[ti],
                    direction = shadeDirSlider.Value,
                    intensity = shadeIntSlider.Value / 100.0 } };
                webView.CoreWebView2.PostWebMessageAsJson(JsonConvert.SerializeObject(msg));
            }
            catch { }
        }

        // Işık zamanı: null = sistem saati (canlı); değer = sabitlenmiş olay anı
        private void SendLightTime(DateTime? t)
        {
            if (!isInitialized) return;
            try
            {
                var msg = new { type = "set_light_time", data = new {
                    time = t.HasValue ? t.Value.ToString("yyyy-MM-ddTHH:mm:ss") : null } };
                webView.CoreWebView2.PostWebMessageAsJson(JsonConvert.SerializeObject(msg));
            }
            catch { }
        }

        // Zaman filtresi açıksa ışık, bitiş kaydırıcısının anına sabitlenir
        private void SyncLightTimeToFilter()
        {
            if (!chkSunlight.Checked) return;
            if (chkTimeFilter.Checked && minDate != DateTime.MaxValue)
                SendLightTime(SliderToDate(timeSliderEnd));
            else
                SendLightTime(null);
        }
        
        private void SendMapStyle(int idx)
        {
            if (!isInitialized) return;
            try
            {
                var msg = new { type = "change_map_style", data = new { index = idx } };
                webView.CoreWebView2.PostWebMessageAsJson(JsonConvert.SerializeObject(msg));
            }
            catch { }
        }
        
        private void SendViewportFilterToggle(bool enabled)
        {
            if (!isInitialized) return;
            try
            {
                var msg = new { type = "toggle_viewport_filter", data = new { enabled = enabled } };
                webView.CoreWebView2.PostWebMessageAsJson(JsonConvert.SerializeObject(msg));
            }
            catch { }
        }
        
        // ==================== OLAY İŞLEYİCİLER ====================
        
        private void OnStyleChanged(object sender, EventArgs e)
        {
            lblOpacityVal.Text = opacitySlider.Value + "%";
            SendStyleToMap(GetCurrentStyle());
        }
        
        private void OnPinStyleChanged(object sender, EventArgs e)
        {
            if (!isInitialized) return;
            var pinModes = new string[] { "circle", "symbol", "balloon", "clock" };
            int pmIdx = Math.Max(0, Math.Min(cmbPinStyle.SelectedIndex, pinModes.Length - 1));
            var ps = new { mode = pinModes[pmIdx],
                color = string.Format("#{0:X2}{1:X2}{2:X2}", btnColor.BackColor.R, btnColor.BackColor.G, btnColor.BackColor.B),
                opacity = opacitySlider.Value / 100.0 };
            SendPinStyleToMap(ps);
        }
        
        private void ChkTerrain_CheckedChanged(object sender, EventArgs e)
        {
            lblExaggeration.Enabled = chkTerrain.Checked;
            exaggerationSlider.Enabled = chkTerrain.Checked;
            SendTerrainToggle(chkTerrain.Checked);
        }

        private void ExaggerationSlider_ValueChanged(object sender, EventArgs e)
        {
            double exaggeration = exaggerationSlider.Value / 10.0;
            lblExaggeration.Text = Loc.tf("fmt_exaggeration", exaggeration);
            if (chkTerrain.Checked)
                SendTerrainExaggeration(exaggeration);
        }

        private void ChkSat3D_CheckedChanged(object sender, EventArgs e)
        {
            if (chkSat3D.Checked)
            {
                // Mevcut durumu sakla, sonra Esri Uydu (index 2) + 3D Arazi'yi kur.
                // Mevcut combobox/checkbox olayları tetiklenir; tüm mesajlaşma onlardan akar.
                sat3DPrevStyleIdx = cmbMapStyle.SelectedIndex;
                sat3DPrevTerrain = chkTerrain.Checked;
                cmbMapStyle.SelectedIndex = 2;
                if (!chkTerrain.Checked) chkTerrain.Checked = true;
            }
            else
            {
                cmbMapStyle.SelectedIndex = sat3DPrevStyleIdx;
                chkTerrain.Checked = sat3DPrevTerrain;
            }
        }

        private void ChkSunlight_CheckedChanged(object sender, EventArgs e)
        {
            // Güneş/Ay modu açıkken manuel gölge kontrolleri devre dışı (astronomi yönetir)
            bool manual = !chkSunlight.Checked;
            cmbShadeTone.Enabled = manual;
            shadeDirSlider.Enabled = manual;
            shadeIntSlider.Enabled = manual;
            lblShadeTone.Enabled = manual;
            lblShadeDir.Enabled = manual;
            lblShadeInt.Enabled = manual;

            if (chkSunlight.Checked)
            {
                // Önce zamanı kur (filtre açıksa olay anı, değilse canlı), sonra ışığı aç
                if (chkTimeFilter.Checked && minDate != DateTime.MaxValue)
                    SendLightTime(SliderToDate(timeSliderEnd));
                else
                    SendLightTime(null);
            }
            SendSunlightToggle(chkSunlight.Checked);
        }
        private void CmbMapStyle_Changed(object sender, EventArgs e) { SendMapStyle(cmbMapStyle.SelectedIndex); }

        private void BtnRoute_Click(object sender, EventArgs e)
        {
            var rf = new RouteForm(CreateRouteSnapshot);
            rf.Show(this);
        }

        // Rota penceresine verilen anlık durum: görünür katmanların zaman filtresinden
        // geçen ZAMANLI kayıtları + harita stili + 3D arazi durumu
        private RouteSnapshot CreateRouteSnapshot()
        {
            bool filterOn = chkTimeFilter.Checked && minDate != DateTime.MaxValue;
            var startT = filterOn ? SliderToDate(timeSliderStart) : DateTime.MinValue;
            var endT = filterOn ? SliderToDate(timeSliderEnd) : DateTime.MaxValue;

            var snapLayers = new List<KmlLayer>();
            foreach (var l in layers)
            {
                if (!l.Visible) continue;
                var nl = new KmlLayer();
                nl.Name = l.Name;
                nl.Color = l.Color;
                nl.Points = l.Points.Where(p => p.Timestamp != DateTime.MinValue &&
                    (!filterOn || (p.Timestamp >= startT && p.Timestamp <= endT))).ToList();
                snapLayers.Add(nl);
            }
            return new RouteSnapshot {
                Layers = snapLayers,
                MapStyleIndex = cmbMapStyle.SelectedIndex,
                TerrainEnabled = chkTerrain.Checked,
                Exaggeration = exaggerationSlider.Value / 10.0
            };
        }
        private void ChkViewportFilter_CheckedChanged(object sender, EventArgs e) { SendViewportFilterToggle(chkViewportFilter.Checked); }
        
        private void BtnColor_Click(object sender, EventArgs e)
        {
            using (var cd = new ColorDialog() { Color = btnColor.BackColor, FullOpen = true })
            {
                if (cd.ShowDialog() == DialogResult.OK)
                {
                    btnColor.BackColor = cd.Color;
                    lblColor.Text = string.Format("#{0:X2}{1:X2}{2:X2}", cd.Color.R, cd.Color.G, cd.Color.B);
                    OnStyleChanged(sender, e);
                }
            }
        }
        
        private void WebView_WebMessageReceived(object sender,
            Microsoft.Web.WebView2.Core.CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                var msg = e.TryGetWebMessageAsString();
                if (string.IsNullOrEmpty(msg)) return;
                dynamic data = JsonConvert.DeserializeObject(msg);
                
                if (data.type == "log")
                {
                    lblStatus.Text = string.Format("[{0}] {1}", data.level, data.message);
                }
                else if (data.type == "click")
                {
                    lblCoord.Text = string.Format("Lat: {0:F6} Lng: {1:F6}", (double)data.lat, (double)data.lng);
                }
                else if (data.type == "pin_click")
                {
                    lblCoord.Text = string.Format("Pin: {0}", data.name);
                }
                else if (data.type == "draw_complete")
                {
                    lblStatus.Text = Loc.tf("fmt_drawing_km", (double)data.distanceKm);
                }
                else if (data.type == "copy_text")
                {
                    try
                    {
                        string txt = (string)data.text;
                        if (!string.IsNullOrEmpty(txt))
                        {
                            Clipboard.SetText(txt);
                            lblStatus.Text = Loc.t("status_copied") + txt;
                        }
                    }
                    catch (Exception cx) { lblStatus.Text = Loc.t("status_copy_error") + cx.Message; }
                }
                else if (data.type == "map_ready")
                {
                    OnMapReady();
                }
            }
            catch { }
        }
        
        // "3D'yi otomatik aç": harita hazır olunca (JS 'map_ready' gönderir) Uydu 3D'yi bir kez etkinleştir.
        // chkSat3D işaretlenir -> harita stili Esri Uydu olur + 3D Arazi açılır + pitch otomatik 45°'ye gider.
        // OSM stil listesinde kalır; kullanıcı tek tıkla geri dönebilir.
        private void OnMapReady()
        {
            // 3D otomatik acma kapatildi: kullanici street map + English acilmasini istedi.
            // 3D, chkSat3D kutusuyle manuel acilabilir.
        }
        
        private object GetCurrentStyle()
        {
            string dashArray = "none";
            switch (cmbLineType.SelectedIndex)
            {
                case 0: dashArray = "none"; break;
                case 1: dashArray = "10,10"; break;
                case 2: dashArray = "2,6"; break;
            }
            return new
            {
                color = string.Format("#{0:X2}{1:X2}{2:X2}", btnColor.BackColor.R, btnColor.BackColor.G, btnColor.BackColor.B),
                weight = (int)numWeight.Value,
                opacity = opacitySlider.Value / 100.0,
                dashArray = dashArray,
                arrowhead = chkArrowhead.Checked
            };
        }
        
        // ==================== KML/KMZ PARSER ====================
        
        private string ExtractKmlFromKmz(string kmzPath)
        {
            using (var archive = ZipFile.OpenRead(kmzPath))
            {
                foreach (var entry in archive.Entries)
                {
                    if (entry.Name.ToLower().EndsWith(".kml") && !entry.Name.StartsWith("."))
                    {
                        using (var reader = new StreamReader(entry.Open()))
                            return reader.ReadToEnd();
                    }
                }
            }
            return null;
        }
        
        private List<GeoPoint> ParseKmlPoints(string kmlContent)
        {
            var points = new List<GeoPoint>();
            try
            {
                XDocument doc = XDocument.Parse(kmlContent);
                XNamespace ns = "http://www.opengis.net/kml/2.2";
                XNamespace gxNs = "http://www.google.com/kml/ext/2.2";
                
                foreach (var placemark in doc.Descendants(ns + "Placemark"))
                {
                    var point = ParsePlacemark(placemark, ns, gxNs);
                    if (point != null) points.Add(point);
                }
                
                if (points.Count == 0)
                {
                    foreach (var placemark in doc.Descendants("Placemark"))
                    {
                        var point = ParsePlacemark(placemark, ns, gxNs);
                        if (point != null) points.Add(point);
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception("KML parse hatası: " + ex.Message, ex);
            }
            return points;
        }
        
        private GeoPoint ParsePlacemark(XElement placemark, XNamespace ns, XNamespace gxNs)
        {
            try
            {
                string name = "", desc = "";
                var nameEl = placemark.Element(ns + "name");
                if (nameEl != null) name = nameEl.Value;
                var descEl = placemark.Element(ns + "description");
                if (descEl != null) desc = descEl.Value;
                
                DateTime timestamp = DateTime.MinValue;
                var ts = placemark.Element(ns + "TimeStamp");
                if (ts != null) { var when = ts.Element(ns + "when"); if (when != null) DateTime.TryParse(when.Value, out timestamp); }
                
                if (timestamp == DateTime.MinValue)
                {
                    var tspan = placemark.Element(ns + "TimeSpan");
                    if (tspan != null) { var begin = tspan.Element(ns + "begin"); if (begin != null) DateTime.TryParse(begin.Value, out timestamp); }
                }
                
                if (timestamp == DateTime.MinValue)
                {
                    var gts = placemark.Element(gxNs + "TimeStamp");
                    if (gts != null) { var when = gts.Element(gxNs + "when"); if (when != null) DateTime.TryParse(when.Value, out timestamp); }
                }
                
                if (timestamp == DateTime.MinValue)
                {
                    var ed = placemark.Element(ns + "ExtendedData");
                    if (ed != null)
                    {
                        foreach (var data in ed.Elements(ns + "Data"))
                        {
                            var attr = data.Attribute("name");
                            if (attr != null && (attr.Value.ToLower().Contains("time") || attr.Value.ToLower().Contains("date") || attr.Value.ToLower().Contains("timestamp")))
                            {
                                var val = data.Element(ns + "value");
                                if (val != null) { DateTime.TryParse(val.Value, out timestamp); break; }
                            }
                        }
                    }
                }
                
                var pointEl = placemark.Element(ns + "Point");
                if (pointEl == null)
                {
                    var mg = placemark.Element(ns + "MultiGeometry");
                    if (mg != null) pointEl = mg.Element(ns + "Point");
                }
                if (pointEl == null) return null;
                
                var coords = pointEl.Element(ns + "coordinates");
                if (coords == null) return null;
                
                string[] parts = coords.Value.Trim().Split(',');
                if (parts.Length < 2) return null;
                
                double lng, lat, alt = 0;
                if (!double.TryParse(parts[0].Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out lng)) return null;
                if (!double.TryParse(parts[1].Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out lat)) return null;
                if (parts.Length >= 3) double.TryParse(parts[2].Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out alt);
                
                return new GeoPoint { Latitude = lat, Longitude = lng, Altitude = alt, Name = name, Description = desc, Timestamp = timestamp };
            }
            catch { return null; }
        }
        
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F5 && webView != null && isInitialized) { webView.Reload(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
    
    public class GeoPoint
    {
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public double Altitude { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public DateTime Timestamp { get; set; }

        // --- HTS (xlsx) içe aktarımından gelen ek alanlar; KMZ'de boş kalır ---
        public string CellId { get; set; }            // baz alanının lider ID'si (DB anahtarı)
        public string CellCode { get; set; }          // opr:X(KOD) içindeki kod
        public string Operator { get; set; }          // Vodafone / Turkcell / Avea
        public string Address { get; set; }           // baz adresi
        public int Azimuth { get; set; }              // -1 = bilinmiyor
        public int[] CandidateAzimuths { get; set; }  // azimut yoksa: kulenin bilinen sektör yönleri
        public bool AddressAmbiguous { get; set; }    // adres yedeğinde çoklu koordinat
        public string SubscriberNumber { get; set; }  // BAZ bu numaraya ait
        public string OtherNumber { get; set; }       // görüşülen taraf
        public string RecordType { get; set; }        // Aradı / Arandı / Gprs / SMS...
        public string Imei { get; set; }
        public string Duration { get; set; }

        public GeoPoint()
        {
            Name = ""; Description = ""; CellId = ""; CellCode = ""; Operator = "";
            Address = ""; SubscriberNumber = ""; OtherNumber = ""; RecordType = "";
            Imei = ""; Duration = ""; Azimuth = -1; CandidateAzimuths = new int[0];
        }
    }
    
    public class KmlLayer
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string FilePath { get; set; }
        public Color Color { get; set; }
        public bool Visible { get; set; }
        public string IconType { get; set; }   // "damla" | "telefon" | "baz"
        public List<GeoPoint> Points { get; set; }

        public KmlLayer()
        {
            Id = Guid.NewGuid().ToString("N").Substring(0, 8);
            Color = Color.FromArgb(255, 51, 0);
            Visible = true;
            IconType = "damla";
            Points = new List<GeoPoint>();
        }
    }
}
