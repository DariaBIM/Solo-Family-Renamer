using System;
using System.Collections.Generic;
using System.Globalization;
using PdfSharp;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using ZimovetsPluginLibrary.Parameters.Export.Models;

namespace ZimovetsPluginLibrary.Parameters.Export.Services
{
    /// <summary>
    /// Minimal PDF exporter for ExportTable summary + optional results grid.
    /// Uses system fonts (Arial) with Unicode embedding (PDFsharp).
    /// </summary>
    public class PdfExportService
    {
        private const double Margin = 36d;
        private const double MaxRowHeight = 72d;
        private const double HeaderRowHeight = 22d;

        public void Export(
            ExportTable summaryTable,
            IDictionary<string, int> statusCounts,
            ExportTable resultsTable,
            string filePath,
            PdfExportOptions options)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("File path cannot be empty.", nameof(filePath));
            }

            if (options == null)
            {
                options = new PdfExportOptions();
            }

            using (PdfDocument document = new PdfDocument())
            {
                document.Info.Title = options.Title ?? "Export";
                document.Info.Creator = "ZimovetsPluginLibrary.Parameters.Export";

                bool hasResults = options.IncludeResultsTable
                    && resultsTable != null
                    && resultsTable.Columns != null
                    && resultsTable.Columns.Count > 0;

                if (!hasResults)
                {
                    PdfPage page = document.AddPage();
                    page.Size = PageSize.A4;
                    page.Orientation = PageOrientation.Portrait;
                    XGraphics gfx = XGraphics.FromPdfPage(page);
                    XFont titleFont;
                    XFont bodyFont;
                    XFont smallFont;
                    CreateFonts(options.FontFamilyName, out titleFont, out bodyFont, out smallFont);
                    double y = Margin;
                    y = DrawDocumentHeader(gfx, page, titleFont, bodyFont, options, y);
                    y = DrawSummarySections(gfx, page, bodyFont, smallFont, summaryTable, statusCounts, y);
                    DrawFooter(gfx, page, smallFont, options, 1, 1);
                    gfx.Dispose();
                }
                else
                {
                    WriteResultsDocument(document, summaryTable, statusCounts, resultsTable, options);
                }

                document.Save(filePath);
            }
        }

        private static void WriteResultsDocument(
            PdfDocument document,
            ExportTable summaryTable,
            IDictionary<string, int> statusCounts,
            ExportTable resultsTable,
            PdfExportOptions options)
        {
            XFont titleFont;
            XFont bodyFont;
            XFont smallFont;
            CreateFonts(options.FontFamilyName, out titleFont, out bodyFont, out smallFont);
            XFont headerFont = CreateUnicodeFont(options.FontFamilyName, 7, XFontStyle.Bold);

            List<PdfPage> pages = new List<PdfPage>();
            PdfPage page = CreateResultsPage(document, options);
            pages.Add(page);
            XGraphics gfx = XGraphics.FromPdfPage(page);

            double y = Margin;
            y = DrawDocumentHeader(gfx, page, titleFont, bodyFont, options, y);
            y = DrawSummarySections(gfx, page, bodyFont, smallFont, summaryTable, statusCounts, y);
            y += 8d;

            double contentWidth = page.Width.Point - (Margin * 2d);
            double[] colWidths = ComputeColumnWidths(resultsTable, contentWidth);

            if (y + HeaderRowHeight + 20d > page.Height.Point - Margin - 24d)
            {
                gfx.Dispose();
                page = CreateResultsPage(document, options);
                pages.Add(page);
                gfx = XGraphics.FromPdfPage(page);
                y = Margin;
            }

            y = DrawTableHeader(gfx, page, headerFont, resultsTable, colWidths, y);

            int rowCount = resultsTable.Rows != null ? resultsTable.Rows.Count : 0;
            for (int rowIndex = 0; rowIndex < rowCount; rowIndex++)
            {
                ExportRow row = resultsTable.Rows[rowIndex];
                double rowHeight = MeasureRowHeight(gfx, smallFont, resultsTable, row, colWidths);
                if (rowHeight > MaxRowHeight)
                {
                    rowHeight = MaxRowHeight;
                }

                if (y + rowHeight > page.Height.Point - Margin - 24d)
                {
                    gfx.Dispose();
                    page = CreateResultsPage(document, options);
                    pages.Add(page);
                    gfx = XGraphics.FromPdfPage(page);
                    y = Margin;
                    y = DrawTableHeader(gfx, page, headerFont, resultsTable, colWidths, y);
                }

                bool alt = rowIndex % 2 == 1;
                y = DrawTableRow(gfx, page, smallFont, resultsTable, row, colWidths, y, rowHeight, alt);
            }

            gfx.Dispose();

            int totalPages = pages.Count;
            for (int i = 0; i < totalPages; i++)
            {
                XGraphics stamp = XGraphics.FromPdfPage(pages[i], XGraphicsPdfPageOptions.Append);
                DrawFooter(stamp, pages[i], smallFont, options, i + 1, totalPages);
                stamp.Dispose();
            }
        }

        private static PdfPage CreateResultsPage(PdfDocument document, PdfExportOptions options)
        {
            PdfPage page = document.AddPage();
            page.Size = PageSize.A4;
            page.Orientation = options.LandscapeForResults
                ? PageOrientation.Landscape
                : PageOrientation.Portrait;
            return page;
        }

        private static void CreateFonts(
            string fontFamily,
            out XFont titleFont,
            out XFont bodyFont,
            out XFont smallFont)
        {
            string family = string.IsNullOrWhiteSpace(fontFamily) ? "Arial" : fontFamily.Trim();
            titleFont = CreateUnicodeFont(family, 14, XFontStyle.Bold);
            bodyFont = CreateUnicodeFont(family, 9, XFontStyle.Regular);
            smallFont = CreateUnicodeFont(family, 7, XFontStyle.Regular);
        }

        private static XFont CreateUnicodeFont(string family, double size, XFontStyle style)
        {
            XPdfFontOptions options = new XPdfFontOptions(PdfFontEncoding.Unicode);
            try
            {
                return new XFont(family, size, style, options);
            }
            catch
            {
                return new XFont("Arial", size, style, options);
            }
        }

        private static double DrawDocumentHeader(
            XGraphics gfx,
            PdfPage page,
            XFont titleFont,
            XFont bodyFont,
            PdfExportOptions options,
            double y)
        {
            XBrush brush = XBrushes.Black;
            gfx.DrawString(options.Title ?? string.Empty, titleFont, brush, new XPoint(Margin, y));
            y += titleFont.GetHeight() + 4d;

            if (!string.IsNullOrEmpty(options.Subtitle))
            {
                gfx.DrawString(options.Subtitle, bodyFont, brush, new XPoint(Margin, y));
                y += bodyFont.GetHeight() + 2d;
            }

            if (!string.IsNullOrEmpty(options.ModeLabel))
            {
                gfx.DrawString("Mode: " + options.ModeLabel, bodyFont, brush, new XPoint(Margin, y));
                y += bodyFont.GetHeight() + 8d;
            }
            else
            {
                y += 6d;
            }

            return y;
        }

        private static double DrawSummarySections(
            XGraphics gfx,
            PdfPage page,
            XFont bodyFont,
            XFont smallFont,
            ExportTable summaryTable,
            IDictionary<string, int> statusCounts,
            double y)
        {
            double contentWidth = page.Width.Point - (Margin * 2d);
            y = DrawSectionTitle(gfx, bodyFont, "Check Context / Summary", Margin, y);
            y += 2d;

            if (summaryTable != null && summaryTable.Rows != null)
            {
                for (int i = 0; i < summaryTable.Rows.Count; i++)
                {
                    ExportRow row = summaryTable.Rows[i];
                    if (row == null)
                    {
                        continue;
                    }

                    string field = row.GetValue("Field");
                    string value = row.GetValue("Value");
                    string line = field + ": " + value;
                    double h = MeasureWrappedHeight(gfx, line, smallFont, contentWidth);
                    if (y + h > page.Height.Point - Margin - 24d)
                    {
                        break;
                    }

                    DrawWrappedString(gfx, line, smallFont, XBrushes.Black, Margin, y, contentWidth, h);
                    y += h + 1d;
                }
            }

            y += 8d;
            if (statusCounts != null && statusCounts.Count > 0)
            {
                y = DrawSectionTitle(gfx, bodyFont, "Status Counts", Margin, y);
                y += 2d;
                foreach (KeyValuePair<string, int> kv in statusCounts)
                {
                    if (kv.Value <= 0)
                    {
                        continue;
                    }

                    string line = kv.Key + ": " + kv.Value.ToString(CultureInfo.InvariantCulture);
                    double h = smallFont.GetHeight();
                    if (y + h > page.Height.Point - Margin - 24d)
                    {
                        break;
                    }

                    gfx.DrawString(line, smallFont, XBrushes.Black, new XPoint(Margin, y));
                    y += h + 1d;
                }
            }

            return y;
        }

        private static double DrawSectionTitle(XGraphics gfx, XFont font, string text, double x, double y)
        {
            gfx.DrawString(text, font, XBrushes.Black, new XPoint(x, y));
            return y + font.GetHeight() + 2d;
        }

        private static double[] ComputeColumnWidths(ExportTable table, double contentWidth)
        {
            int count = table.Columns.Count;
            double[] widths = new double[count];
            double[] weights = new double[count];
            double weightSum = 0d;

            for (int i = 0; i < count; i++)
            {
                string key = table.Columns[i] != null ? table.Columns[i].Key : string.Empty;
                double w = 1d;
                if (string.Equals(key, "Result", StringComparison.OrdinalIgnoreCase)) w = 0.5d;
                else if (string.Equals(key, "MatchMethod", StringComparison.OrdinalIgnoreCase)) w = 0.8d;
                else if (string.Equals(key, "Status", StringComparison.OrdinalIgnoreCase)) w = 1.1d;
                else if (string.Equals(key, "IdB", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(key, "IdA", StringComparison.OrdinalIgnoreCase)) w = 0.7d;
                else if (string.Equals(key, "DistanceMm", StringComparison.OrdinalIgnoreCase)) w = 0.7d;
                else if (string.Equals(key, "ValueB", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(key, "ValueABefore", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(key, "ValueAAfter", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(key, "ErrorReason", StringComparison.OrdinalIgnoreCase)) w = 1.3d;
                weights[i] = w;
                weightSum += w;
            }

            for (int i = 0; i < count; i++)
            {
                widths[i] = contentWidth * (weights[i] / weightSum);
            }

            return widths;
        }

        private static double DrawTableHeader(
            XGraphics gfx,
            PdfPage page,
            XFont font,
            ExportTable table,
            double[] colWidths,
            double y)
        {
            double x = Margin;
            double height = HeaderRowHeight;
            gfx.DrawRectangle(XBrushes.LightGray, x, y, page.Width.Point - (Margin * 2d), height);

            for (int i = 0; i < table.Columns.Count; i++)
            {
                ExportColumn col = table.Columns[i];
                string header = col != null ? (col.Header ?? string.Empty) : string.Empty;
                XRect rect = new XRect(x + 1d, y + 2d, colWidths[i] - 2d, height - 3d);
                DrawWrappedString(gfx, header, font, XBrushes.Black, rect.X, rect.Y, rect.Width, rect.Height);
                gfx.DrawRectangle(XPens.Gray, x, y, colWidths[i], height);
                x += colWidths[i];
            }

            return y + height;
        }

        private static double MeasureRowHeight(
            XGraphics gfx,
            XFont font,
            ExportTable table,
            ExportRow row,
            double[] colWidths)
        {
            double max = font.GetHeight() + 4d;
            for (int i = 0; i < table.Columns.Count; i++)
            {
                string key = table.Columns[i] != null ? table.Columns[i].Key : string.Empty;
                string text = row != null ? row.GetValue(key) : string.Empty;
                double h = MeasureWrappedHeight(gfx, text, font, colWidths[i] - 2d) + 4d;
                if (h > max)
                {
                    max = h;
                }
            }

            return max;
        }

        private static double DrawTableRow(
            XGraphics gfx,
            PdfPage page,
            XFont font,
            ExportTable table,
            ExportRow row,
            double[] colWidths,
            double y,
            double rowHeight,
            bool alternating)
        {
            double x = Margin;
            if (alternating)
            {
                gfx.DrawRectangle(XBrushes.WhiteSmoke, x, y, page.Width.Point - (Margin * 2d), rowHeight);
            }

            for (int i = 0; i < table.Columns.Count; i++)
            {
                string key = table.Columns[i] != null ? table.Columns[i].Key : string.Empty;
                string text = row != null ? row.GetValue(key) : string.Empty;
                XRect rect = new XRect(x + 1d, y + 2d, colWidths[i] - 2d, rowHeight - 3d);
                DrawWrappedString(gfx, text, font, XBrushes.Black, rect.X, rect.Y, rect.Width, rect.Height);
                gfx.DrawRectangle(XPens.LightGray, x, y, colWidths[i], rowHeight);
                x += colWidths[i];
            }

            return y + rowHeight;
        }

        private static void DrawFooter(
            XGraphics gfx,
            PdfPage page,
            XFont font,
            PdfExportOptions options,
            int pageNumber,
            int totalPages)
        {
            double y = page.Height.Point - Margin + 8d;
            string left = options.FooterLeft ?? string.Empty;
            string right;
            if (totalPages > 0)
            {
                right = "Page " + pageNumber.ToString(CultureInfo.InvariantCulture)
                    + " / " + totalPages.ToString(CultureInfo.InvariantCulture);
            }
            else
            {
                right = "Page " + pageNumber.ToString(CultureInfo.InvariantCulture);
            }

            gfx.DrawString(left, font, XBrushes.Gray, new XPoint(Margin, y));
            XSize size = gfx.MeasureString(right, font);
            gfx.DrawString(right, font, XBrushes.Gray, new XPoint(page.Width.Point - Margin - size.Width, y));
        }

        private static double MeasureWrappedHeight(XGraphics gfx, string text, XFont font, double maxWidth)
        {
            if (string.IsNullOrEmpty(text))
            {
                return font.GetHeight();
            }

            if (maxWidth <= 1d)
            {
                return font.GetHeight();
            }

            string normalized = text.Replace("\r\n", "\n").Replace('\r', '\n');
            string[] paragraphs = normalized.Split('\n');
            double lineHeight = font.GetHeight();
            double total = 0d;

            for (int p = 0; p < paragraphs.Length; p++)
            {
                string para = paragraphs[p];
                if (string.IsNullOrEmpty(para))
                {
                    total += lineHeight;
                    continue;
                }

                string[] words = para.Split(new[] { ' ' }, StringSplitOptions.None);
                string line = string.Empty;
                for (int w = 0; w < words.Length; w++)
                {
                    string word = words[w];
                    string test = string.IsNullOrEmpty(line) ? word : line + " " + word;
                    if (gfx.MeasureString(test, font).Width <= maxWidth)
                    {
                        line = test;
                    }
                    else
                    {
                        if (!string.IsNullOrEmpty(line))
                        {
                            total += lineHeight;
                        }

                        line = word;
                        while (gfx.MeasureString(line, font).Width > maxWidth && line.Length > 1)
                        {
                            int fit = FindFitLength(gfx, line, font, maxWidth);
                            if (fit < 1)
                            {
                                fit = 1;
                            }

                            total += lineHeight;
                            line = line.Substring(fit);
                        }
                    }
                }

                if (!string.IsNullOrEmpty(line))
                {
                    total += lineHeight;
                }
            }

            return Math.Max(total, lineHeight);
        }

        private static void DrawWrappedString(
            XGraphics gfx,
            string text,
            XFont font,
            XBrush brush,
            double x,
            double y,
            double maxWidth,
            double maxHeight)
        {
            if (string.IsNullOrEmpty(text) || maxWidth <= 1d || maxHeight <= 1d)
            {
                return;
            }

            string normalized = text.Replace("\r\n", "\n").Replace('\r', '\n');
            string[] paragraphs = normalized.Split('\n');
            double lineHeight = font.GetHeight();
            double cursorY = y;
            double bottom = y + maxHeight;

            for (int p = 0; p < paragraphs.Length; p++)
            {
                string para = paragraphs[p];
                List<string> lines = WrapParagraph(gfx, para, font, maxWidth);
                for (int i = 0; i < lines.Count; i++)
                {
                    if (cursorY + lineHeight > bottom + 0.5d)
                    {
                        // Indicate truncation.
                        gfx.DrawString("…", font, brush, new XPoint(x, Math.Max(y, bottom - lineHeight)));
                        return;
                    }

                    gfx.DrawString(lines[i], font, brush, new XPoint(x, cursorY));
                    cursorY += lineHeight;
                }
            }
        }

        private static List<string> WrapParagraph(XGraphics gfx, string para, XFont font, double maxWidth)
        {
            List<string> lines = new List<string>();
            if (string.IsNullOrEmpty(para))
            {
                lines.Add(string.Empty);
                return lines;
            }

            string[] words = para.Split(new[] { ' ' }, StringSplitOptions.None);
            string line = string.Empty;
            for (int w = 0; w < words.Length; w++)
            {
                string word = words[w];
                string test = string.IsNullOrEmpty(line) ? word : line + " " + word;
                if (gfx.MeasureString(test, font).Width <= maxWidth)
                {
                    line = test;
                }
                else
                {
                    if (!string.IsNullOrEmpty(line))
                    {
                        lines.Add(line);
                    }

                    line = word;
                    while (gfx.MeasureString(line, font).Width > maxWidth && line.Length > 1)
                    {
                        int fit = FindFitLength(gfx, line, font, maxWidth);
                        if (fit < 1)
                        {
                            fit = 1;
                        }

                        lines.Add(line.Substring(0, fit));
                        line = line.Substring(fit);
                    }
                }
            }

            if (!string.IsNullOrEmpty(line) || lines.Count == 0)
            {
                lines.Add(line);
            }

            return lines;
        }

        private static int FindFitLength(XGraphics gfx, string text, XFont font, double maxWidth)
        {
            int low = 1;
            int high = text.Length;
            int best = 1;
            while (low <= high)
            {
                int mid = (low + high) / 2;
                if (gfx.MeasureString(text.Substring(0, mid), font).Width <= maxWidth)
                {
                    best = mid;
                    low = mid + 1;
                }
                else
                {
                    high = mid - 1;
                }
            }

            return best;
        }
    }
}
