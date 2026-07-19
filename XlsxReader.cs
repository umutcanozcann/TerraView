using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;

namespace MapsApp
{
    /// <summary>
    /// Minimal XLSX okuyucu. XLSX = ZIP + XML olduğu için, KMZ'de kullandığımız
    /// System.IO.Compression + XDocument ikilisiyle dışa bağımlılık olmadan okunur.
    /// Hücreler metin olarak döner; HTS dosyalarında tarihler zaten metin tutuluyor.
    /// </summary>
    public static class XlsxReader
    {
        /// <summary>Tüm sayfaları satır listesi olarak okur.</summary>
        public static List<List<string[]>> ReadSheets(string path)
        {
            var sheets = new List<List<string[]>>();
            using (var zip = ZipFile.OpenRead(path))
            {
                var shared = ReadSharedStrings(zip);

                // Sayfa dosyalarını sıralı işle (sheet1, sheet2, ...)
                var sheetEntries = zip.Entries
                    .Where(e => e.FullName.StartsWith("xl/worksheets/sheet", StringComparison.OrdinalIgnoreCase)
                                && e.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(e => SheetOrder(e.FullName))
                    .ToList();

                foreach (var entry in sheetEntries)
                    sheets.Add(ReadSheet(entry, shared));
            }
            return sheets;
        }

        private static int SheetOrder(string name)
        {
            var digits = new string(Path.GetFileNameWithoutExtension(name).Where(char.IsDigit).ToArray());
            int n;
            return int.TryParse(digits, out n) ? n : 0;
        }

        private static List<string> ReadSharedStrings(ZipArchive zip)
        {
            var list = new List<string>();
            var entry = zip.GetEntry("xl/sharedStrings.xml");
            if (entry == null) return list;

            using (var s = entry.Open())
            {
                var doc = XDocument.Load(s);
                XNamespace ns = doc.Root.Name.Namespace;
                foreach (var si in doc.Root.Elements(ns + "si"))
                {
                    // <si> doğrudan <t> ya da biçimlendirilmiş <r><t> parçaları içerebilir
                    var text = string.Concat(si.Descendants(ns + "t").Select(t => t.Value));
                    list.Add(text);
                }
            }
            return list;
        }

        private static List<string[]> ReadSheet(ZipArchiveEntry entry, List<string> shared)
        {
            var rows = new List<string[]>();
            using (var s = entry.Open())
            {
                var doc = XDocument.Load(s);
                XNamespace ns = doc.Root.Name.Namespace;
                var data = doc.Root.Element(ns + "sheetData");
                if (data == null) return rows;

                foreach (var row in data.Elements(ns + "row"))
                {
                    var cells = new Dictionary<int, string>();
                    int maxCol = -1;

                    foreach (var c in row.Elements(ns + "c"))
                    {
                        int col = ColumnIndex((string)c.Attribute("r"));
                        if (col < 0) continue;

                        string type = (string)c.Attribute("t");
                        string val = null;

                        if (type == "inlineStr")
                        {
                            var isEl = c.Element(ns + "is");
                            if (isEl != null)
                                val = string.Concat(isEl.Descendants(ns + "t").Select(t => t.Value));
                        }
                        else
                        {
                            var v = c.Element(ns + "v");
                            if (v != null)
                            {
                                if (type == "s")
                                {
                                    int idx;
                                    if (int.TryParse(v.Value, out idx) && idx >= 0 && idx < shared.Count)
                                        val = shared[idx];
                                }
                                else
                                {
                                    val = v.Value;
                                }
                            }
                        }

                        if (val != null)
                        {
                            cells[col] = val;
                            if (col > maxCol) maxCol = col;
                        }
                    }

                    var arr = new string[maxCol + 1];
                    for (int i = 0; i <= maxCol; i++)
                    {
                        string v;
                        arr[i] = cells.TryGetValue(i, out v) ? v : "";
                    }
                    rows.Add(arr);
                }
            }
            return rows;
        }

        /// <summary>"BC12" -> 54 (0 tabanlı sütun indeksi)</summary>
        private static int ColumnIndex(string cellRef)
        {
            if (string.IsNullOrEmpty(cellRef)) return -1;
            int col = 0, i = 0;
            while (i < cellRef.Length && char.IsLetter(cellRef[i]))
            {
                col = col * 26 + (char.ToUpperInvariant(cellRef[i]) - 'A' + 1);
                i++;
            }
            return col - 1;
        }
    }
}
