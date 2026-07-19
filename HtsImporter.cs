using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace MapsApp
{
    public class HtsImportResult
    {
        public List<GeoPoint> Points = new List<GeoPoint>();
        public string SubscriberNumber = "";   // BAZ hangi numaraya aitse o
        public int TotalRecords;               // baz alanı olan toplam kayıt
        public int ByFileCoord;                // konum dosyadaki koordinattan
        public int ById;                       // konum lider ID -> DB
        public int ByAddress;                  // konum adres -> DB (yedek)
        public int NoLocation;                 // hiçbiri
        public int WithAzimuth;                // azimutu kesin bilinen

        public string Summary()
        {
            return string.Format(
                "{0} kayıt · konum: {1} dosyadan, {2} ID ile, {3} adresten, {4} çözülemedi · azimut: {5}",
                TotalRecords, ByFileCoord, ById, ByAddress, NoLocation, WithAzimuth);
        }
    }

    /// <summary>
    /// UYAP HTS (xlsx) dosyalarını okur ve baz konumlarını çözer.
    ///
    /// Konum çözüm zinciri (doğrulanmış):
    ///   1. Dosyada koordinat varsa (Ağustos 2025 sonrası tip) -> doğrudan kullan
    ///   2. Baz alanının lider ID'si -> BStationIndex.hucre           (eski tipte %100)
    ///   3. Adres -> BStationIndex.adres                              (yedek)
    /// Azimut her durumda hucre.angle'dan; yoksa aday sektörler Faz 2'de çizilir.
    ///
    /// Kural: BAZ (Numara) sütunu her zaman NUMARA sütunundaki kişiye aittir;
    /// bu yüzden kişi-baz / karşı-baz dosyaları aynı kodla okunur.
    /// </summary>
    public static class HtsImporter
    {
        // "435291559181 - opr:Vodafone(LV853615O351559181) - ADRES[, 38.315219- 27.135917]"
        private static readonly Regex BazPattern = new Regex(
            @"^\s*(?<id>\d{6,})\s*-\s*opr:(?<opr>[^\(]+)\((?<kod>[^\)]*)\)\s*-\s*(?<rest>.+)$",
            RegexOptions.Compiled | RegexOptions.Singleline);

        private static readonly Regex CoordTail = new Regex(
            @"^(?<adr>.*?),?\s*(?<lat>\d{1,2}[.,]\d{3,})\s*-\s*(?<lng>\d{1,3}[.,]\d{3,})\s*$",
            RegexOptions.Compiled | RegexOptions.Singleline);

        public static string DefaultIndexDbPath()
        {
            // Önce uygulama klasörü, sonra bilinen veri klasörü
            string local = Path.Combine(Application_StartupPath(), "BStationIndex.db");
            if (File.Exists(local)) return local;
            return @"C:\UYAPGoruntuleyici\BStationIndex.db";
        }

        private static string Application_StartupPath()
        {
            return AppDomain.CurrentDomain.BaseDirectory;
        }

        public static HtsImportResult Import(string xlsxPath, string indexDbPath)
        {
            var res = new HtsImportResult();
            var sheets = XlsxReader.ReadSheets(xlsxPath);

            SQLiteConnection con = null;
            SQLiteCommand byId = null, byAddr = null, bySector = null;
            try
            {
                if (!string.IsNullOrEmpty(indexDbPath) && File.Exists(indexDbPath))
                {
                    con = new SQLiteConnection("Data Source=" + indexDbPath + ";Read Only=True;");
                    con.Open();
                    byId = new SQLiteCommand("SELECT lat,lng,angle FROM hucre WHERE id=@id", con);
                    byId.Parameters.Add("@id", System.Data.DbType.Int64);
                    byAddr = new SQLiteCommand("SELECT lat,lng,nkoord FROM adres WHERE adr=@a", con);
                    byAddr.Parameters.Add("@a", System.Data.DbType.String);
                    bySector = new SQLiteCommand(
                        "SELECT DISTINCT angle FROM sektor WHERE lat=@la AND lng=@lo ORDER BY angle", con);
                    bySector.Parameters.Add("@la", System.Data.DbType.Double);
                    bySector.Parameters.Add("@lo", System.Data.DbType.Double);
                }

                foreach (var rows in sheets)
                    ParseSheet(rows, res, byId, byAddr, bySector);
            }
            finally
            {
                if (byId != null) byId.Dispose();
                if (byAddr != null) byAddr.Dispose();
                if (bySector != null) bySector.Dispose();
                if (con != null) con.Dispose();
            }
            return res;
        }

        private static void ParseSheet(List<string[]> rows, HtsImportResult res,
                                       SQLiteCommand byId, SQLiteCommand byAddr,
                                       SQLiteCommand bySector)
        {
            // Aynı kule için aday sektörleri tekrar tekrar sorgulamamak adına önbellek
            var sectorCache = new Dictionary<string, int[]>();

            int cNum = -1, cTip = -1, cOther = -1, cDate = -1, cDur = -1, cImei = -1, cBaz = -1;
            bool inSection = false;

            foreach (var row in rows)
            {
                if (row.Length == 0) continue;
                string first = (row[0] ?? "").Trim();

                // Yeni bölüm başlığı
                if (first.Equals("SIRA NO", StringComparison.OrdinalIgnoreCase))
                {
                    cNum = cTip = cOther = cDate = cDur = cImei = cBaz = -1;
                    for (int i = 0; i < row.Length; i++)
                    {
                        string h = (row[i] ?? "").Trim();
                        if (h.Length == 0) continue;
                        if (h.Equals("NUMARA", StringComparison.OrdinalIgnoreCase)) cNum = i;
                        else if (h.StartsWith("BAZ", StringComparison.OrdinalIgnoreCase)) cBaz = i;
                        else if (h.StartsWith("TARİH", StringComparison.OrdinalIgnoreCase) ||
                                 h.StartsWith("TARIH", StringComparison.OrdinalIgnoreCase)) cDate = i;
                        else if (h.StartsWith("SÜRE", StringComparison.OrdinalIgnoreCase) ||
                                 h.StartsWith("SURE", StringComparison.OrdinalIgnoreCase)) cDur = i;
                        else if (h.Equals("IMEI", StringComparison.OrdinalIgnoreCase)) cImei = i;
                        else if (h.StartsWith("DİĞER NUMARA", StringComparison.OrdinalIgnoreCase) ||
                                 h.StartsWith("DIGER NUMARA", StringComparison.OrdinalIgnoreCase)) cOther = i;
                        else if (h.StartsWith("TİP", StringComparison.OrdinalIgnoreCase) ||
                                 h.StartsWith("TIP", StringComparison.OrdinalIgnoreCase)) cTip = i;
                    }
                    inSection = (cBaz >= 0);   // yalnızca baz sütunu olan bölümler konum üretir
                    continue;
                }

                if (!inSection) continue;
                if (cBaz >= row.Length) continue;

                string baz = (row[cBaz] ?? "").Trim();
                if (baz.Length == 0 || baz.IndexOf("opr:", StringComparison.OrdinalIgnoreCase) < 0) continue;

                var m = BazPattern.Match(baz);
                if (!m.Success) continue;

                res.TotalRecords++;

                var p = new GeoPoint();
                p.CellId = m.Groups["id"].Value;
                p.Operator = m.Groups["opr"].Value.Trim();
                p.CellCode = m.Groups["kod"].Value.Trim();

                string rest = m.Groups["rest"].Value.Trim();
                double lat = 0, lng = 0;
                bool haveCoord = false;

                var cm = CoordTail.Match(rest);
                if (cm.Success)
                {
                    string adr = cm.Groups["adr"].Value.Trim();
                    if (TryNum(cm.Groups["lat"].Value, out lat) && TryNum(cm.Groups["lng"].Value, out lng))
                    {
                        haveCoord = true;
                        p.Address = adr;
                        res.ByFileCoord++;
                    }
                    else p.Address = rest;
                }
                else p.Address = rest;

                // 2) ID -> indeks DB (azimut da buradan)
                long idNum;
                bool idOk = long.TryParse(p.CellId, out idNum);
                if (byId != null && idOk)
                {
                    byId.Parameters["@id"].Value = idNum;
                    using (var r = byId.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            if (!haveCoord && !r.IsDBNull(0) && !r.IsDBNull(1))
                            {
                                lat = r.GetDouble(0); lng = r.GetDouble(1);
                                haveCoord = true; res.ById++;
                            }
                            if (!r.IsDBNull(2)) { p.Azimuth = r.GetInt32(2); res.WithAzimuth++; }
                        }
                    }
                }

                // 3) Adres -> indeks DB (yedek)
                if (!haveCoord && byAddr != null && p.Address.Length > 0)
                {
                    byAddr.Parameters["@a"].Value = p.Address.ToUpperInvariant().Trim();
                    using (var r = byAddr.ExecuteReader())
                    {
                        if (r.Read() && !r.IsDBNull(0) && !r.IsDBNull(1))
                        {
                            lat = r.GetDouble(0); lng = r.GetDouble(1);
                            haveCoord = true; res.ByAddress++;
                            p.AddressAmbiguous = !r.IsDBNull(2) && r.GetInt32(2) > 1;
                        }
                    }
                }

                if (!haveCoord) { res.NoLocation++; continue; }

                // Azimut bilinmiyorsa: bu kulenin bilinen sektör yönleri = aday koniler
                if (p.Azimuth < 0 && bySector != null)
                {
                    string key = lat.ToString("F6", CultureInfo.InvariantCulture) + "," +
                                 lng.ToString("F6", CultureInfo.InvariantCulture);
                    int[] cand;
                    if (!sectorCache.TryGetValue(key, out cand))
                    {
                        var list = new List<int>();
                        bySector.Parameters["@la"].Value = lat;
                        bySector.Parameters["@lo"].Value = lng;
                        using (var r = bySector.ExecuteReader())
                            while (r.Read()) if (!r.IsDBNull(0)) list.Add(r.GetInt32(0));
                        cand = list.ToArray();
                        sectorCache[key] = cand;
                    }
                    p.CandidateAzimuths = cand;
                }

                p.Latitude = lat;
                p.Longitude = lng;
                p.SubscriberNumber = Get(row, cNum);
                p.RecordType = Get(row, cTip);
                p.OtherNumber = Get(row, cOther);
                p.Imei = Get(row, cImei);
                p.Duration = Get(row, cDur);
                p.Timestamp = ParseDate(Get(row, cDate));
                p.Name = "opr:" + p.Operator + "(" + p.CellCode + ") " + p.Address;
                p.Description = BuildDesc(p);

                if (res.SubscriberNumber.Length == 0 && p.SubscriberNumber.Length > 0)
                    res.SubscriberNumber = p.SubscriberNumber;

                res.Points.Add(p);
            }
        }

        private static string BuildDesc(GeoPoint p)
        {
            var sb = new System.Text.StringBuilder();
            if (p.RecordType.Length > 0) sb.Append("Tür: ").Append(p.RecordType).Append("  ");
            if (p.Duration.Length > 0) sb.Append("Süre: ").Append(p.Duration).Append("  ");
            if (p.OtherNumber.Length > 0) sb.Append("Diğer no: ").Append(p.OtherNumber).Append("  ");
            if (p.Imei.Length > 0) sb.Append("IMEI: ").Append(p.Imei).Append("  ");
            sb.Append("Hücre: ").Append(p.CellId);
            if (p.Azimuth >= 0) sb.Append("  Azimut: ").Append(p.Azimuth).Append("°");
            return sb.ToString();
        }

        private static string Get(string[] row, int idx)
        {
            if (idx < 0 || idx >= row.Length || row[idx] == null) return "";
            return row[idx].Trim();
        }

        private static bool TryNum(string s, out double v)
        {
            s = (s ?? "").Replace(',', '.');
            return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        }

        private static DateTime ParseDate(string s)
        {
            if (string.IsNullOrEmpty(s)) return DateTime.MinValue;
            string[] fmts = { "dd.MM.yyyy HH:mm:ss", "dd.MM.yyyy HH:mm", "dd.MM.yyyy",
                              "yyyy-MM-dd HH:mm:ss", "yyyy-MM-ddTHH:mm:ss" };
            DateTime d;
            if (DateTime.TryParseExact(s.Trim(), fmts, CultureInfo.InvariantCulture,
                                       DateTimeStyles.None, out d)) return d;
            if (DateTime.TryParse(s.Trim(), out d)) return d;
            return DateTime.MinValue;
        }
    }
}
