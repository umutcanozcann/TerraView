using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

namespace MapsApp
{
    /// <summary>
    /// Basit sözlük tabanlı i18n (bağımlılıksız). Çalışma sırasında dil
    /// değiştirilebilir: SetLang() -> Apply() kayıtlı kontrollerin metnini
    /// yeniler + Changed olayı combo/dinamik parçaları tazeler.
    /// Kayıtlı kontroller <see cref="Reg"/> ile, dinamik metinler <see cref="SetText"/>
    /// veya <see cref="t"/> ile ayarlanır.
    /// </summary>
    public static class Loc
    {
        public enum Lang { TR = 0, EN = 1 }

        public static Lang Current = Lang.EN;
        public static event Action Changed;

        // Dil değişiminde metni yenilenecek kontroller -> çeviri anahtarı
        static readonly Dictionary<Control, string> _reg = new Dictionary<Control, string>();

        public static string t(string key)
        {
            var d = Current == Lang.EN ? EN : TR;
            string s;
            return d.TryGetValue(key, out s) ? s : key;
        }

        // Biçimli metin: tf("fmt_x", deger) -> string.Format(t("fmt_x"), deger)
        public static string tf(string key, params object[] args)
        {
            return string.Format(t(key), args);
        }

        /// Kayıtlı kontrol: metni ayarla + dil değişiminde yeniden uygula.
        public static void Reg(Control c, string key)
        {
            c.Text = t(key);
            _reg[c] = key;
        }

        /// Dinamik kontrol: yalnız metni ayarla (kayıt yok; bir sonraki ayarlamada güncel dili alır).
        public static void SetText(Control c, string key)
        {
            c.Text = t(key);
        }

        public static void SetLang(Lang lang)
        {
            if (Current == lang) return;
            Current = lang;
            Save(lang);
            Apply();
            if (Changed != null) Changed();
        }

        public static void Apply()
        {
            foreach (var kv in _reg)
            {
                try { kv.Key.Text = t(kv.Value); } catch { }
            }
        }

        // ===================== KALICILIK =====================
        static string SettingsPath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "TerraView", "language.txt");
            }
        }

        public static void Load()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    string s = File.ReadAllText(SettingsPath).Trim().ToLowerInvariant();
                    Current = (s == "en") ? Lang.EN : Lang.TR;
                }
            }
            catch { }
        }

        static void Save(Lang lang)
        {
            try
            {
                string dir = Path.GetDirectoryName(SettingsPath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(SettingsPath, lang == Lang.EN ? "en" : "tr");
            }
            catch { }
        }

        // ===================== SÖZLÜKLER =====================
        static readonly Dictionary<string, string> TR = new Dictionary<string, string>
        {
            // ---- Genel ----
            ["app_title"]        = "TerraView - KML Harita Görüntüleyici",
            ["title_error"]      = "Hata",
            ["title_info"]       = "Bilgi",
            ["lang_label"]       = "Dil:",
            ["lang_tr"]          = "Türkçe",
            ["lang_en"]          = "English",

            // ---- Katmanlar ----
            ["grp_layers"]       = "Katmanlar (Layer)",
            ["btn_add_kml"]      = "+ KML/KMZ",
            ["btn_add_hts"]      = "+ HTS (xlsx)",

            // ---- Zaman Filtresi ----
            ["grp_time"]         = "Zaman Filtresi",
            ["chk_time_filter"]  = "Zaman filtresini etkinleştir",
            ["lbl_time_range"]   = "Aralık: --",
            ["fmt_time_range"]   = "Aralık: {0:dd.MM.yyyy HH:mm} - {1:dd.MM.yyyy HH:mm}",
            ["lbl_time_start"]   = "Başlangıç: --",
            ["fmt_time_start"]   = "Başlangıç: {0:dd.MM.yyyy HH:mm}",
            ["lbl_time_end"]     = "Bitiş: --",
            ["fmt_time_end"]     = "Bitiş: {0:dd.MM.yyyy HH:mm}",
            ["lbl_step_win"]     = "Pencereyi kaydır:",
            ["btn_step_back"]    = "◀",
            ["lbl_step_unit"]    = "dk",
            ["btn_step_fwd"]     = "▶",

            // ---- Görünüm ----
            ["grp_style"]        = "Görünüm",
            ["sec_map_view"]     = "Harita ve Görünüm",
            ["sec_drawing"]      = "Çizim Stili",
            ["sec_3d_terrain"]   = "3D ve Arazi",
            ["sec_sector"]       = "Sektör Analizi",
            ["lbl_map_style"]    = "Harita:",
            ["lbl_color"]        = "Çizgi Rengi:",
            ["lbl_weight"]       = "Kalınlık:",
            ["lbl_type"]         = "Tip:",
            ["lbl_opacity"]      = "Opaklık:",
            ["chk_arrowhead"]    = "Ok ucu",
            ["lbl_pin_style"]    = "Pin:",
            ["chk_terrain"]      = "3D Arazi",
            ["chk_viewport"]     = "Görünen pinler",
            ["chk_auto_frame"]   = "Otomatik çerçevele (yeni veride)",
            ["fmt_exaggeration"] = "Yükseklik abartma: {0:0.0}x",
            ["chk_sunlight"]     = "Güneş/Ay ışığı (gerçek zamanlı gölge)",
            ["chk_auto_sectors"] = "Sektör konilerini otomatik çiz",
            ["chk_sectors_all"]  = "Azimutsuzları da çiz (aday yönler)",
            ["fmt_sector_range"] = "Sektör menzili: {0:0.0} km",
            ["chk_sector_terrain"] = "Arazi engeli uygula (görüş hattı)",
            ["lbl_antenna_h"]    = "Anten yüksekliği:",
            ["lbl_ant_unit"]     = "m",
            ["chk_sat3d"]        = "Uydu 3D (Esri Uydu + Arazi)",
            ["chk_sat_buildings"] = "3D binalar (OSM kapsamı ölçüsünde)",
            ["lbl_shade_tone"]   = "Gölge tonu:",
            ["fmt_light_dir"]    = "Işık yönü: {0}°",
            ["fmt_shadow_int"]   = "Gölge şiddeti: {0}%",
            ["btn_route"]        = "Rota Analizi...",

            // ---- Harita stilleri (combo öğeleri) ----
            ["style_osm"]            = "OpenStreetMap",
            ["style_opentopo"]       = "OpenTopoMap",
            ["style_esri_sat"]       = "Esri Uydu",
            ["style_esri_street"]    = "Esri Sokak",
            ["style_esri_topo"]      = "Esri Topo",
            ["style_esri_gray"]      = "Esri Gri",
            ["style_esri_natgeo"]    = "Esri NatGeo",
            ["style_carto_light"]    = "CartoDB Açık",
            ["style_carto_dark"]     = "CartoDB Koyu",
            ["style_carto_voyager"]  = "CartoDB Voyager",
            ["style_cyclosm"]        = "CyclOSM",
            ["style_osm_humanitarian"] = "OSM Humanitarian",
            ["style_wikimedia"]      = "Wikimedia",
            ["style_vector_liberty"]   = "Vektör: Liberty",
            ["style_vector_bright"]    = "Vektör: Bright",
            ["style_vector_positron"]  = "Vektör: Positron",

            // ---- Çizgi tipleri (combo) ----
            ["line_solid"]  = "Düz",
            ["line_dashed"] = "Kesikli",
            ["line_dotted"] = "Noktalı",

            // ---- Pin stilleri (combo) ----
            ["pin_circle"]    = "Daire",
            ["pin_drop"]      = "Damla Pin",
            ["pin_numbered"]  = "Sayılı Balon",
            ["pin_clock"]     = "Saat Kadranı",

            // ---- Gölge tonları (combo) ----
            ["shade_brown"]    = "Kahverengi",
            ["shade_gray"]     = "Gri",
            ["shade_coolblue"] = "Soğuk Mavi",

            // ---- Katman editörü simge combo ----
            ["icon_drop"]  = "Damla",
            ["icon_phone"] = "Telefon",
            ["icon_base"]  = "Baz",

            // ---- Durum çubuğu ----
            ["status_ready"]            = "Hazır",
            ["fmt_pin_count"]           = "Pin: {0}",
            ["status_webview_starting"] = "WebView2 başlatılıyor...",
            ["status_index_notfound"]   = "index.html bulunamadı!",
            ["status_error"]            = "Hata: ",
            ["status_hts_reading"]      = "HTS okunuyor: ",
            ["status_hts_error"]        = "HTS hatası: ",
            ["status_loading"]          = "Yükleniyor: ",
            ["status_send_error"]       = "Gönderim hatası: ",
            ["status_copied"]           = "Panoya kopyalandı: ",
            ["status_copy_error"]       = "Kopyalama hatası: ",

            // ---- MessageBox ----
            ["msg_webview_fail"]   = "WebView2 başlatılamadı: ",
            ["msg_no_base_record"] = "Konumlandırılabilir baz kaydı bulunamadı: ",
            ["msg_no_location"]    = "{0} kayıt konumlandırılamadı.",
            ["msg_hts_fail"]       = "HTS okunamadı: ",
            ["msg_no_kml_in_kmz"]  = "KMZ içinde KML bulunamadı: ",
            ["msg_no_pins"]        = "Pin bulunamadı: ",

            // ---- Rota formu ----
            ["route_title"]         = "Rota Analizi",
            ["btn_refresh"]         = "Ana pencereden yenile",
            ["lbl_day"]             = "Gün:",
            ["lbl_start"]           = "Başlangıç:",
            ["lbl_end"]             = "Bitiş:",
            ["btn_night"]           = "Gece 22→03",
            ["lbl_suspects"]        = "Şüpheliler (katmanlar):",
            ["lbl_merge"]           = "Yakın bazları birleştir (m):",
            ["lbl_dwell"]           = "Kısa ziyaret eşiği (dk):",
            ["chk_event_light"]     = "Olay anı ışığı (aralık bitişindeki Güneş/Ay)",
            ["route_invalid_range"] = "Geçersiz aralık: bitiş, başlangıçtan sonra olmalı",
            ["all_days"]            = "Tüm günler",

            // ---- HTS içe aktarma çıktısı ----
            ["hts_summary"]  = "{0} kayıt · konum: {1} dosyadan, {2} ID ile, {3} adresten, {4} çözülemedi · azimut: {5}",
            ["hts_type"]     = "Tür: ",
            ["hts_duration"] = "Süre: ",
            ["hts_otherno"]  = "Diğer no: ",
            ["hts_cell"]     = "Hücre: ",

            // ---- Ek: dosya diyalogları / uyarılar / dinamik ----
            ["fmt_drawing_km"]     = "Çizim: {0:F2} km",
            ["status_map_ready"]   = "Harita hazır.",
            ["status_load_error"]  = "Yükleme hatası.",
            ["status_removed"]     = " kaldırıldı.",
            ["dlg_hts_title"]      = "HTS dosyası seç (UYAP xlsx)",
            ["dlg_hts_filter"]     = "HTS Excel (*.xlsx)|*.xlsx|Tüm dosyalar (*.*)|*.*",
            ["dlg_kml_title"]      = "KML veya KMZ Dosyası Seçin",
            ["dlg_kml_filter"]     = "KML/KMZ Dosyaları (*.kml,*.kmz)|*.kml;*.kmz|Tüm Dosyalar (*.*)|*.*",
            ["title_warning"]      = "Uyarı",
            ["msg_idxdb_extra"]    = "\n\nNot: BStationIndex.db bulunamadı. Koordinatı dosyada olmayan (eski tip) HTS kayıtları çözülemez.\nBeklenen konum: {0}",
            ["msg_idxdb_needed"]   = "BStationIndex.db bulunamadı; eski tip (koordinatsız) HTS için gerekli.\n",
            ["msg_build_index"]    = "Üretmek için: python tools\\build_index.py",

            // ---- Rota formu: kolon + süre/rota formatları ----
            ["col_arrival"]    = "Varış",
            ["col_departure"]  = "Ayrılış",
            ["col_duration"]   = "Süre",
            ["fmt_dur_hm"]     = "{0}s {1}dk",
            ["fmt_dur_m"]      = "{0}dk",
            ["fmt_dur_lt1"]    = "<1dk",
            ["fmt_route_info"] = "{0} durak (ham: {1}) · {2:dd.MM HH:mm} – {3:dd.MM HH:mm}",
            ["hts_azimuth"]    = "Azimut",
        };

        static readonly Dictionary<string, string> EN = new Dictionary<string, string>
        {
            // ---- General ----
            ["app_title"]        = "TerraView - KML Map Viewer",
            ["title_error"]      = "Error",
            ["title_info"]       = "Info",
            ["lang_label"]       = "Language:",
            ["lang_tr"]          = "Türkçe",
            ["lang_en"]          = "English",

            // ---- Layers ----
            ["grp_layers"]       = "Layers",
            ["btn_add_kml"]      = "+ KML/KMZ",
            ["btn_add_hts"]      = "+ HTS (xlsx)",

            // ---- Time filter ----
            ["grp_time"]         = "Time Filter",
            ["chk_time_filter"]  = "Enable time filter",
            ["lbl_time_range"]   = "Range: --",
            ["fmt_time_range"]   = "Range: {0:dd.MM.yyyy HH:mm} - {1:dd.MM.yyyy HH:mm}",
            ["lbl_time_start"]   = "Start: --",
            ["fmt_time_start"]   = "Start: {0:dd.MM.yyyy HH:mm}",
            ["lbl_time_end"]     = "End: --",
            ["fmt_time_end"]     = "End: {0:dd.MM.yyyy HH:mm}",
            ["lbl_step_win"]     = "Shift window:",
            ["btn_step_back"]    = "◀",
            ["lbl_step_unit"]    = "min",
            ["btn_step_fwd"]     = "▶",

            // ---- Appearance ----
            ["grp_style"]        = "Appearance",
            ["sec_map_view"]     = "Map & View",
            ["sec_drawing"]      = "Drawing Style",
            ["sec_3d_terrain"]   = "3D & Terrain",
            ["sec_sector"]       = "Sector Analysis",
            ["lbl_map_style"]    = "Map:",
            ["lbl_color"]        = "Line color:",
            ["lbl_weight"]       = "Width:",
            ["lbl_type"]         = "Type:",
            ["lbl_opacity"]      = "Opacity:",
            ["chk_arrowhead"]    = "Arrowhead",
            ["lbl_pin_style"]    = "Pin:",
            ["chk_terrain"]      = "3D Terrain",
            ["chk_viewport"]     = "Visible pins",
            ["chk_auto_frame"]   = "Auto-frame (on new data)",
            ["fmt_exaggeration"] = "Height exaggeration: {0:0.0}x",
            ["chk_sunlight"]     = "Sun/Moon light (real-time shadow)",
            ["chk_auto_sectors"] = "Auto-draw sector cones",
            ["chk_sectors_all"]  = "Also draw non-azimuth (candidate directions)",
            ["fmt_sector_range"] = "Sector range: {0:0.0} km",
            ["chk_sector_terrain"] = "Apply terrain obstacle (line of sight)",
            ["lbl_antenna_h"]    = "Antenna height:",
            ["lbl_ant_unit"]     = "m",
            ["chk_sat3d"]        = "Satellite 3D (Esri Satellite + Terrain)",
            ["chk_sat_buildings"] = "3D buildings (OSM coverage extent)",
            ["lbl_shade_tone"]   = "Shade tone:",
            ["fmt_light_dir"]    = "Light direction: {0}°",
            ["fmt_shadow_int"]   = "Shadow intensity: {0}%",
            ["btn_route"]        = "Route Analysis...",

            // ---- Map styles (combo items) ----
            ["style_osm"]            = "OpenStreetMap",
            ["style_opentopo"]       = "OpenTopoMap",
            ["style_esri_sat"]       = "Esri Satellite",
            ["style_esri_street"]    = "Esri Street",
            ["style_esri_topo"]      = "Esri Topo",
            ["style_esri_gray"]      = "Esri Gray",
            ["style_esri_natgeo"]    = "Esri NatGeo",
            ["style_carto_light"]    = "CartoDB Light",
            ["style_carto_dark"]     = "CartoDB Dark",
            ["style_carto_voyager"]  = "CartoDB Voyager",
            ["style_cyclosm"]        = "CyclOSM",
            ["style_osm_humanitarian"] = "OSM Humanitarian",
            ["style_wikimedia"]      = "Wikimedia",
            ["style_vector_liberty"]   = "Vector: Liberty",
            ["style_vector_bright"]    = "Vector: Bright",
            ["style_vector_positron"]  = "Vector: Positron",

            // ---- Line types (combo) ----
            ["line_solid"]  = "Solid",
            ["line_dashed"] = "Dashed",
            ["line_dotted"] = "Dotted",

            // ---- Pin styles (combo) ----
            ["pin_circle"]    = "Circle",
            ["pin_drop"]      = "Drop Pin",
            ["pin_numbered"]  = "Numbered Bubble",
            ["pin_clock"]     = "Clock Face",

            // ---- Shade tones (combo) ----
            ["shade_brown"]    = "Brown",
            ["shade_gray"]     = "Gray",
 ["shade_coolblue"] = "Cool Blue",

            // ---- Layer editor icon combo ----
            ["icon_drop"]  = "Drop",
            ["icon_phone"] = "Phone",
            ["icon_base"]  = "Base",

            // ---- Status bar ----
            ["status_ready"]            = "Ready",
            ["fmt_pin_count"]           = "Pins: {0}",
            ["status_webview_starting"] = "Starting WebView2...",
            ["status_index_notfound"]   = "index.html not found!",
            ["status_error"]            = "Error: ",
            ["status_hts_reading"]      = "Reading HTS: ",
            ["status_hts_error"]        = "HTS error: ",
            ["status_loading"]          = "Loading: ",
            ["status_send_error"]       = "Send error: ",
            ["status_copied"]           = "Copied to clipboard: ",
            ["status_copy_error"]       = "Copy error: ",

            // ---- MessageBox ----
            ["msg_webview_fail"]   = "WebView2 could not be started: ",
            ["msg_no_base_record"] = "No locationable base record found: ",
            ["msg_no_location"]    = "{0} records could not be located.",
            ["msg_hts_fail"]       = "Could not read HTS: ",
            ["msg_no_kml_in_kmz"]  = "No KML found inside KMZ: ",
 ["msg_no_pins"]        = "No pins found: ",

            // ---- Route form ----
            ["route_title"]         = "Route Analysis",
            ["btn_refresh"]         = "Refresh from main window",
            ["lbl_day"]             = "Day:",
            ["lbl_start"]           = "Start:",
            ["lbl_end"]             = "End:",
            ["btn_night"]           = "Night 22→03",
            ["lbl_suspects"]        = "Suspects (layers):",
            ["lbl_merge"]           = "Merge nearby bases (m):",
            ["lbl_dwell"]           = "Short-visit threshold (min):",
            ["chk_event_light"]     = "Event-time light (Sun/Moon at range end)",
            ["route_invalid_range"] = "Invalid range: end must be after start",
            ["all_days"]            = "All days",

            // ---- HTS import output ----
            ["hts_summary"]  = "{0} records · located: {1} from files, {2} by ID, {3} from address, {4} unresolved · azimuth: {5}",
            ["hts_type"]     = "Type: ",
            ["hts_duration"] = "Duration: ",
            ["hts_otherno"]  = "Other no: ",
            ["hts_cell"]     = "Cell: ",

            // ---- Extra: file dialogs / warnings / dynamic ----
            ["fmt_drawing_km"]     = "Drawing: {0:F2} km",
            ["status_map_ready"]   = "Map ready.",
            ["status_load_error"]  = "Load error.",
            ["status_removed"]     = " removed.",
            ["dlg_hts_title"]      = "Select HTS file (UYAP xlsx)",
            ["dlg_hts_filter"]     = "HTS Excel (*.xlsx)|*.xlsx|All files (*.*)|*.*",
            ["dlg_kml_title"]      = "Select KML or KMZ File",
            ["dlg_kml_filter"]     = "KML/KMZ Files (*.kml,*.kmz)|*.kml;*.kmz|All Files (*.*)|*.*",
            ["title_warning"]      = "Warning",
            ["msg_idxdb_extra"]    = "\n\nNote: BStationIndex.db not found. HTS records without coordinates (legacy type) cannot be resolved.\nExpected location: {0}",
            ["msg_idxdb_needed"]   = "BStationIndex.db not found; required for legacy (no-coordinate) HTS.\n",
            ["msg_build_index"]    = "To generate: python tools\\build_index.py",

            // ---- Route form: columns + duration/route formats ----
            ["col_arrival"]    = "Arrival",
            ["col_departure"]  = "Departure",
            ["col_duration"]   = "Duration",
            ["fmt_dur_hm"]     = "{0}h {1}m",
            ["fmt_dur_m"]      = "{0}m",
            ["fmt_dur_lt1"]    = "<1m",
            ["fmt_route_info"] = "{0} stops (raw: {1}) · {2:dd.MM HH:mm} – {3:dd.MM HH:mm}",
            ["hts_azimuth"]    = "Azimuth",
        };
    }
}