#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace CRM_Revcare_
{
    internal sealed record PdfKpiItem(string Label, string Value);

    internal sealed record PdfTableSection(
        string Heading,
        IReadOnlyList<string> Headers,
        IReadOnlyList<IReadOnlyList<string>> Rows,
        IReadOnlyList<double>? WeightHints = null);

    /// <summary>
    /// Self-contained PDF 1.4 vector report writer (US Letter landscape/portrait) using standard
    /// Helvetica / Helvetica-Bold fonts with automatic pagination, KPI strips, and table formatting.
    /// </summary>
    internal static class PdfReportExporter
    {
        private const double MarginX = 34;
        private const double MarginTop = 34;
        private const double MarginBottom = 38;

        public static void WriteReport(
            string filePath,
            string title,
            string subtitle,
            IReadOnlyList<PdfKpiItem> kpis,
            IReadOnlyList<PdfTableSection> sections,
            string footerText,
            bool landscape = true)
        {
            double pageW = landscape ? 792 : 612;
            double pageH = landscape ? 612 : 792;
            double contentW = pageW - MarginX * 2;

            var pages = new List<StringBuilder>();
            StringBuilder current = new();
            pages.Add(current);
            double cursorY = pageH - MarginTop;

            void NewPage()
            {
                current = new StringBuilder();
                pages.Add(current);
                cursorY = pageH - MarginTop;

                // Continuation header bar
                DrawFilledRect(current, MarginX, cursorY - 22, contentW, 22, 0.08, 0.13, 0.21);
                DrawText(current, MarginX + 10, cursorY - 15, CleanPdfText(title), 10, bold: true, 1, 1, 1);
                cursorY -= 32;
            }

            void EnsureSpace(double needed)
            {
                if (cursorY - needed < MarginBottom)
                    NewPage();
            }

            // Cover / Title Banner
            double bannerH = string.IsNullOrWhiteSpace(subtitle) ? 40 : 54;
            DrawFilledRect(current, MarginX, cursorY - bannerH, contentW, bannerH, 0.08, 0.13, 0.21);
            DrawText(current, MarginX + 12, cursorY - 21, CleanPdfText(title), 14, bold: true, 1, 1, 1);
            if (!string.IsNullOrWhiteSpace(subtitle))
                DrawText(current, MarginX + 12, cursorY - 40, FitText(CleanPdfText(subtitle), contentW - 24, 8.5), 8.5, bold: false, 0.80, 0.85, 0.92);
            cursorY -= (bannerH + 12);

            // KPI Strip
            if (kpis.Count > 0)
            {
                int count = kpis.Count;
                double gap = 6;
                double boxW = (contentW - gap * (count - 1)) / count;
                double boxH = 38;
                EnsureSpace(boxH + 10);

                for (int i = 0; i < count; i++)
                {
                    double x = MarginX + i * (boxW + gap);
                    double y = cursorY - boxH;
                    DrawFilledRect(current, x, y, boxW, boxH, 0.97, 0.98, 0.99);
                    DrawStrokeRect(current, x, y, boxW, boxH, 0.80, 0.84, 0.88);
                    DrawFilledRect(current, x, y, 3, boxH, 0.15, 0.39, 0.92);
                    DrawText(current, x + 8, cursorY - 13, FitText(CleanPdfText(kpis[i].Label).ToUpperInvariant(), boxW - 12, 6.8), 6.8, bold: true, 0.39, 0.45, 0.55);
                    DrawText(current, x + 8, cursorY - 29, FitText(CleanPdfText(kpis[i].Value), boxW - 12, 10.5), 10.5, bold: true, 0.06, 0.09, 0.16);
                }
                cursorY -= (boxH + 14);
            }

            // Table Sections
            foreach (var section in sections)
            {
                int colCount = Math.Max(1, section.Headers.Count);
                double[] widths = ComputeColumnWidths(contentW, section.Headers, section.Rows, section.WeightHints);

                void DrawSectionHeader(bool continued)
                {
                    string hTitle = continued ? $"{section.Heading} (cont.)" : section.Heading;
                    DrawText(current, MarginX, cursorY - 11, CleanPdfText(hTitle), 10.5, bold: true, 0.12, 0.23, 0.37);
                    DrawLine(current, MarginX, cursorY - 15, MarginX + contentW, cursorY - 15, 0.12, 0.23, 0.37, 1.2);
                    cursorY -= 20;

                    double hdrH = 19;
                    DrawFilledRect(current, MarginX, cursorY - hdrH, contentW, hdrH, 0.12, 0.23, 0.37);
                    double cx = MarginX;
                    for (int c = 0; c < colCount; c++)
                    {
                        DrawText(current, cx + 5, cursorY - 13, FitText(CleanPdfText(section.Headers[c]), widths[c] - 8, 7.8), 7.8, bold: true, 1, 1, 1);
                        cx += widths[c];
                    }
                    cursorY -= hdrH;
                }

                EnsureSpace(62);
                DrawSectionHeader(false);

                if (section.Rows.Count == 0)
                {
                    double emptyH = 20;
                    EnsureSpace(emptyH + 4);
                    DrawStrokeRect(current, MarginX, cursorY - emptyH, contentW, emptyH, 0.84, 0.87, 0.91);
                    DrawText(current, MarginX + 6, cursorY - 13, "No records available for the selected scope.", 8, bold: false, 0.45, 0.50, 0.58);
                    cursorY -= (emptyH + 12);
                    continue;
                }

                for (int r = 0; r < section.Rows.Count; r++)
                {
                    var row = section.Rows[r];
                    var wrappedCols = new List<string>[colCount];
                    int maxLines = 1;
                    for (int c = 0; c < colCount; c++)
                    {
                        string cellVal = c < row.Count ? CleanPdfText(row[c]) : "";
                        wrappedCols[c] = WrapText(cellVal, widths[c] - 8, 7.6);
                        if (wrappedCols[c].Count > maxLines) maxLines = wrappedCols[c].Count;
                    }

                    double rowH = maxLines <= 1 ? 17 : (maxLines * 10.2 + 6.5);
                    if (cursorY - rowH < MarginBottom)
                    {
                        NewPage();
                        DrawSectionHeader(true);
                    }

                    double rowTop = cursorY;
                    double rowBottom = rowTop - rowH;
                    if (r % 2 == 1)
                        DrawFilledRect(current, MarginX, rowBottom, contentW, rowH, 0.97, 0.98, 0.99);

                    DrawStrokeRect(current, MarginX, rowBottom, contentW, rowH, 0.84, 0.87, 0.91);
                    double cx = MarginX;
                    for (int c = 0; c < colCount; c++)
                    {
                        if (c > 0)
                            DrawLine(current, cx, rowBottom, cx, rowTop, 0.88, 0.90, 0.93, 0.5);
                        var lines = wrappedCols[c];
                        for (int ln = 0; ln < lines.Count; ln++)
                            DrawText(current, cx + 4, rowTop - 11.5 - ln * 10.2, lines[ln], 7.6, bold: false, 0.12, 0.16, 0.23);
                        cx += widths[c];
                    }
                    cursorY -= rowH;
                }

                cursorY -= 14;
            }

            // Stamp page footers
            int totalPages = pages.Count;
            for (int p = 0; p < totalPages; p++)
            {
                var sb = pages[p];
                DrawLine(sb, MarginX, 26, MarginX + contentW, 26, 0.82, 0.85, 0.89, 0.6);
                DrawText(sb, MarginX, 15, FitText(CleanPdfText(footerText), contentW - 90, 7.5), 7.5, bold: false, 0.45, 0.50, 0.58);
                DrawText(sb, pageW - MarginX - 58, 15, $"Page {p + 1} of {totalPages}", 7.5, bold: true, 0.45, 0.50, 0.58);
            }

            byte[] pdfBytes = AssemblePdfDocument(pages, pageW, pageH);
            string? dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrWhiteSpace(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllBytes(filePath, pdfBytes);
        }

        private static double[] ComputeColumnWidths(
            double totalWidth,
            IReadOnlyList<string> headers,
            IReadOnlyList<IReadOnlyList<string>> rows,
            IReadOnlyList<double>? hints)
        {
            int cols = Math.Max(1, headers.Count);
            if (hints != null && hints.Count == cols && hints.Sum() > 0)
            {
                double sum = hints.Sum();
                return hints.Select(h => totalWidth * (h / sum)).ToArray();
            }

            double[] maxLen = new double[cols];
            for (int c = 0; c < cols; c++)
                maxLen[c] = Math.Max(6, CleanPdfText(headers[c]).Length + 2);

            foreach (var row in rows.Take(40))
            {
                for (int c = 0; c < cols && c < row.Count; c++)
                {
                    int len = CleanPdfText(row[c]).Length;
                    if (len > maxLen[c]) maxLen[c] = Math.Min(34, len);
                }
            }

            double weightSum = maxLen.Sum();
            return maxLen.Select(w => totalWidth * (w / weightSum)).ToArray();
        }

        private static string CleanPdfText(string? input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            string normalized = input
                .Replace("\r", " ")
                .Replace("\n", " ")
                .Replace("\t", " ")
                .Replace("₱", "PHP ")
                .Replace("—", "-")
                .Replace("–", "-")
                .Replace("•", "|")
                .Replace("→", "->");

            var sb = new StringBuilder(normalized.Length);
            foreach (char ch in normalized)
            {
                sb.Append(ch >= 32 && ch <= 126 ? ch : ' ');
            }
            return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }

        private static List<string> WrapText(string text, double maxPoints, double fontSize)
        {
            if (string.IsNullOrEmpty(text)) return [""];
            double avgCharW = fontSize * 0.50;
            int maxChars = Math.Max(4, (int)Math.Floor(maxPoints / avgCharW));
            if (text.Length <= maxChars) return [text];

            var lines = new List<string>();
            var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var line = new StringBuilder();
            foreach (var word in words)
            {
                if (word.Length > maxChars)
                {
                    if (line.Length > 0) { lines.Add(line.ToString()); line.Clear(); }
                    for (int idx = 0; idx < word.Length; idx += maxChars)
                        lines.Add(word.Substring(idx, Math.Min(maxChars, word.Length - idx)));
                    continue;
                }
                int needed = line.Length == 0 ? word.Length : line.Length + 1 + word.Length;
                if (needed > maxChars)
                {
                    lines.Add(line.ToString());
                    line.Clear();
                }
                if (line.Length > 0) line.Append(' ');
                line.Append(word);
            }
            if (line.Length > 0) lines.Add(line.ToString());
            return lines.Count > 0 ? lines : [""];
        }

        private static string FitText(string text, double maxPoints, double fontSize)
        {
            if (string.IsNullOrEmpty(text)) return "";
            double avgCharW = fontSize * 0.51;
            int maxChars = Math.Max(2, (int)Math.Floor(maxPoints / avgCharW));
            if (text.Length <= maxChars) return text;
            return maxChars <= 3 ? text[..maxChars] : text[..(maxChars - 3)] + "...";
        }

        private static string EscapePdfLiteral(string s) =>
            s.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");

        private static string Fmt(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);

        private static void DrawFilledRect(StringBuilder sb, double x, double y, double w, double h, double r, double g, double b)
        {
            sb.Append(CultureInfo.InvariantCulture, $"{Fmt(r)} {Fmt(g)} {Fmt(b)} rg {Fmt(x)} {Fmt(y)} {Fmt(w)} {Fmt(h)} re f\n");
        }

        private static void DrawStrokeRect(StringBuilder sb, double x, double y, double w, double h, double r, double g, double b)
        {
            sb.Append(CultureInfo.InvariantCulture, $"{Fmt(r)} {Fmt(g)} {Fmt(b)} RG 0.5 w {Fmt(x)} {Fmt(y)} {Fmt(w)} {Fmt(h)} re S\n");
        }

        private static void DrawLine(StringBuilder sb, double x1, double y1, double x2, double y2, double r, double g, double b, double w)
        {
            sb.Append(CultureInfo.InvariantCulture, $"{Fmt(r)} {Fmt(g)} {Fmt(b)} RG {Fmt(w)} w {Fmt(x1)} {Fmt(y1)} m {Fmt(x2)} {Fmt(y2)} l S\n");
        }

        private static void DrawText(StringBuilder sb, double x, double y, string text, double fontSize, bool bold, double r, double g, double b)
        {
            string fontRef = bold ? "/F2" : "/F1";
            sb.Append(CultureInfo.InvariantCulture, $"BT {fontRef} {Fmt(fontSize)} Tf {Fmt(r)} {Fmt(g)} {Fmt(b)} rg 1 0 0 1 {Fmt(x)} {Fmt(y)} Tm ({EscapePdfLiteral(text)}) Tj ET\n");
        }

        private static byte[] AssemblePdfDocument(List<StringBuilder> pageStreams, double pageW, double pageH)
        {
            // Object numbering:
            // 1 = Catalog, 2 = Pages, 3 = Font Helvetica, 4 = Font Helvetica-Bold
            // Per page i (0..N-1): PageObj = 5 + i*2, ContentObj = 6 + i*2
            var objects = new List<string>();
            int pageCount = pageStreams.Count;
            string pageKids = string.Join(" ", Enumerable.Range(0, pageCount).Select(i => $"{5 + i * 2} 0 R"));

            objects.Add("<< /Type /Catalog /Pages 2 0 R >>");
            objects.Add($"<< /Type /Pages /Kids [ {pageKids} ] /Count {pageCount} >>");
            objects.Add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");
            objects.Add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>");

            string sizeStr = string.Create(CultureInfo.InvariantCulture, $"{pageW:0.##} {pageH:0.##}");
            for (int i = 0; i < pageCount; i++)
            {
                int pageObjNum = 5 + i * 2;
                int contentObjNum = pageObjNum + 1;
                string streamData = pageStreams[i].ToString();
                int byteLen = Encoding.ASCII.GetByteCount(streamData);

                objects.Add($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {sizeStr}] /Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {contentObjNum} 0 R >>");
                objects.Add($"<< /Length {byteLen} >>\nstream\n{streamData}endstream");
            }

            using var ms = new MemoryStream();
            void WriteAscii(string s)
            {
                byte[] b = Encoding.ASCII.GetBytes(s);
                ms.Write(b, 0, b.Length);
            }

            ms.Write(new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x34, 0x0A, 0x25, 0xE2, 0xE3, 0xCF, 0xD3, 0x0A });
            var offsets = new List<long>(objects.Count + 1) { 0 };
            for (int i = 0; i < objects.Count; i++)
            {
                offsets.Add(ms.Position);
                WriteAscii($"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
            }

            long xrefPos = ms.Position;
            WriteAscii($"xref\n0 {objects.Count + 1}\n");
            WriteAscii("0000000000 65535 f \n");
            for (int i = 1; i < offsets.Count; i++)
                WriteAscii(offsets[i].ToString("0000000000", CultureInfo.InvariantCulture) + " 00000 n \n");

            WriteAscii($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefPos}\n%%EOF\n");
            return ms.ToArray();
        }
    }
}
