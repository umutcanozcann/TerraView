using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MapsApp
{
    /// <summary>
    /// Modern koyu tema: renk sabitleri + kontrol stil yardımcıları.
    /// Sağ menüdeki tüm kontroller bu yardımcılarla koyu temaya uyarlanır.
    /// </summary>
    public static class Ui
    {
        // --- Palet (koyu "hi-fi") ---
        public static readonly Color PanelBg = Color.FromArgb(18, 22, 31);   // panel zemini (en koyu)
        public static readonly Color CardBg  = Color.FromArgb(26, 33, 46);   // kart / bölüm zemini
        public static readonly Color HeadBg  = Color.FromArgb(34, 43, 61);   // bölüm başlığı (bir tık açık)
        public static readonly Color Line    = Color.FromArgb(45, 55, 74);   // sınır
        public static readonly Color Ink     = Color.FromArgb(231, 236, 245);// ana metin
        public static readonly Color Muted   = Color.FromArgb(139, 148, 167);// ikincil metin
        public static readonly Color Accent  = Color.FromArgb(77, 163, 255); // mavi vurgu
        public static readonly Color AccentDk= Color.FromArgb(8, 16, 28);    // vurgu üstü yazı
        public static readonly Color FieldBg = Color.FromArgb(15, 19, 27);   // input zemini

        // --- Stil yardımcıları ---
        public static void Lbl(Label l)
        {
            l.AutoSize = false;
            l.ForeColor = Muted;
            l.BackColor = Color.Transparent;
        }
        public static void LblBright(Label l) { Lbl(l); l.ForeColor = Ink; }

        public static void Chk(CheckBox c)
        {
            c.ForeColor = Ink;
            c.BackColor = Color.Transparent;
            c.FlatStyle = FlatStyle.Flat;
            c.FlatAppearance.BorderSize = 0;
            c.FlatAppearance.MouseOverBackColor = Color.Transparent;
            c.FlatAppearance.MouseDownBackColor = Color.Transparent;
        }

        public static void Cmb(ComboBox c)
        {
            c.FlatStyle = FlatStyle.Flat;
            c.BackColor = FieldBg;
            c.ForeColor = Ink;
        }

        public static void Btn(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.BackColor = HeadBg;
            b.ForeColor = Ink;
            b.FlatAppearance.BorderColor = Line;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(42, 52, 72);
            b.FlatAppearance.MouseDownBackColor = Color.FromArgb(30, 38, 54);
        }

        public static void Prim(Button b)
        {
            Btn(b);
            b.BackColor = Accent;
            b.ForeColor = AccentDk;
            b.FlatAppearance.BorderColor = Accent;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(105, 180, 255);
            b.Font = new Font(b.Font, FontStyle.Bold);
        }

        public static void Num(NumericUpDown n)
        {
            n.BackColor = FieldBg;
            n.ForeColor = Ink;
            n.BorderStyle = BorderStyle.FixedSingle;
            n.TextAlign = HorizontalAlignment.Center;
        }

        public static void Card(GroupBox g)
        {
            g.BackColor = PanelBg;
            g.ForeColor = Ink;
        }

        public static void ListPanel(Panel p)
        {
            p.BackColor = FieldBg;
            p.BorderStyle = BorderStyle.FixedSingle;
        }
    }

    /// <summary>
    /// TrackBar yerine geçen modern kaydırıcı: koyu tema, mavi dolgu + yuvarlak tutamaç.
    /// TrackBar'ın yerini geçen basit API: Value / Minimum / Maximum / ValueChanged / Enabled / TickFrequency.
    /// </summary>
    public class DarkSlider : Control
    {
        private int _min, _max, _val;
        private int _tick = 10; // sadece uyumluluk için (görsel etki yok)
        public event EventHandler ValueChanged;

        public DarkSlider()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable | ControlStyles.UserPaint, true);
            BackColor = Ui.CardBg;
            Height = 28;
            _min = 0; _max = 100; _val = 0;
        }

        public int Minimum { get { return _min; } set { _min = value; Clamp(); } }
        public int Maximum { get { return _max; } set { _max = value; Clamp(); } }
        public int TickFrequency { get { return _tick; } set { _tick = value; } }

        public int Value
        {
            get { return _val; }
            set
            {
                int v = Math.Max(_min, Math.Min(_max, value));
                if (v != _val) { _val = v; Invalidate(); Raise(); }
            }
        }

        private void Clamp()
        {
            int v = Math.Max(_min, Math.Min(_max, _val));
            if (v != _val) { _val = v; Invalidate(); Raise(); }
        }
        private void Raise() { if (ValueChanged != null) ValueChanged(this, EventArgs.Empty); }

        private const int Thumb = 14;
        private Rectangle Track
        {
            get { int h = 4; return new Rectangle(2, (Height - h) / 2, Width - 4, h); }
        }
        private int ThumbX
        {
            get
            {
                int usable = Track.Width - Thumb;
                if (usable <= 0 || _max == _min) return Track.Left;
                return Track.Left + (int)((double)(_val - _min) / (_max - _min) * usable);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Enabled ? Ui.CardBg : Ui.PanelBg);
            var tr = Track;
            int cy = Height / 2;
            int tx = ThumbX;

            // ray
            using (var b = new SolidBrush(Ui.Line))
                g.FillRectangle(b, tr);
            // dolgu (baştan tutamaç ortasına)
            using (var b = new SolidBrush(Enabled ? Ui.Accent : Color.FromArgb(70, 80, 98)))
                g.FillRectangle(b, tr.Left, tr.Top, Math.Max(0, tx + Thumb / 2 - tr.Left), tr.Height);
            // tutamaç
            using (var b = new SolidBrush(Enabled ? Ui.Accent : Color.FromArgb(120, 130, 148)))
                g.FillEllipse(b, tx, cy - Thumb / 2, Thumb, Thumb);
            using (var p = new Pen(Ui.CardBg, 2))
                g.DrawEllipse(p, tx, cy - Thumb / 2, Thumb, Thumb);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Enabled) return;
            Focus();
            FromX(e.X);
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (Enabled && e.Button == MouseButtons.Left) FromX(e.X);
        }
        private void FromX(int x)
        {
            int usable = Track.Width - Thumb;
            if (usable <= 0) return;
            double r = (double)(x - Track.Left - Thumb / 2) / usable;
            r = Math.Max(0, Math.Min(1, r));
            Value = _min + (int)Math.Round(r * (_max - _min));
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!Enabled) return;
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down) { Value -= 1; e.Handled = true; }
            else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up) { Value += 1; e.Handled = true; }
        }
    }

    /// <summary>
    /// Katlanabilir bölüm: başlığa tıklayınca içeriği aç/kapa. Kapalıyken yalnız başlık (30px) kalır.
    /// Durum değişince Toggled tetiklenir → ana form sonraki bölümleri yeniden dizer.
    /// </summary>
    public class CollapsibleSection : Panel
    {
        public const int HeaderHeight = 30;
        private readonly Panel _header;
        private readonly Label _arrow;
        private readonly Label _title;
        private readonly Panel _content;
        private bool _expanded;

        /// <summary>İçerik kontrollerinin konumlanacağı kap (mutlak konum; sy ~6'dan başlatın).</summary>
        public Panel Content { get { return _content; } }

        /// <summary>Aç/kapa sonrası tetiklenir (expanded). Parent sonraki bölümleri yeniden dizer.</summary>
        public event Action<bool> Toggled;

        public CollapsibleSection(string titleKey, int width, bool startExpanded)
        {
            Width = width;
            BackColor = Ui.CardBg;

            _content = new Panel
            {
                Location = new Point(0, HeaderHeight),
                Size = new Size(width, 0),
                BackColor = Ui.CardBg,
                Visible = startExpanded
            };

            _header = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(width, HeaderHeight),
                BackColor = Ui.HeadBg,
                Cursor = Cursors.Hand
            };
            _arrow = new Label
            {
                Location = new Point(7, 6),
                Size = new Size(16, 18),
                Text = startExpanded ? "▾" : "▸",
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Ui.Accent,
                BackColor = Ui.HeadBg,
                Font = new Font("Segoe UI", 9f)
            };
            _title = new Label
            {
                Location = new Point(27, 5),
                Size = new Size(width - 35, 20),
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Ui.Ink,
                BackColor = Ui.HeadBg,
                Font = new Font("Segoe UI", 9.75f, FontStyle.Bold)
            };
            Loc.Reg(_title, titleKey);   // başlık EN/TR çevrilir

            _header.Controls.Add(_arrow);
            _header.Controls.Add(_title);
            Controls.Add(_content);   // önce içerik, sonra başlık (başlık en üstte kalsın)
            Controls.Add(_header);

            EventHandler toggle = (s, e) => SetExpanded(!_expanded);
            _header.Click += toggle;
            _arrow.Click += toggle;
            _title.Click += toggle;

            _expanded = startExpanded;
            ApplyHeight();
        }

        /// <summary>Kontroller yerleştirildikten sonra içerik yüksekliğini ayarla (son sy + alt boşluk).</summary>
        public void SetContentHeight(int h)
        {
            _content.Height = Math.Max(0, h);
            ApplyHeight();
        }

        public void SetExpanded(bool expanded)
        {
            if (_expanded == expanded) return;
            _expanded = expanded;
            _arrow.Text = expanded ? "▾" : "▸";
            _content.Visible = expanded;
            ApplyHeight();
            if (Toggled != null) Toggled(expanded);
        }

        private void ApplyHeight()
        {
            Height = HeaderHeight + (_expanded ? _content.Height : 0);
        }
    }
}