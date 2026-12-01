using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using ZimovetsPluginLibrary.Parameters.Export.Models;

namespace ZimovetsPluginLibrary.Parameters.Export.Services
{
    public class ExcelExportService
    {
        private static readonly char[] InvalidWorksheetCharacters =
        {
            ':', '\\', '/', '?', '*', '[', ']'
        };

        public void Export(ExportTable table, string filePath)
        {
            Export(table, filePath, new ExcelExportOptions());
        }

        public void Export(ExportTable table, string filePath, ExcelExportOptions options)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            List<ExportTable> tables = new List<ExportTable>();
            tables.Add(table);
            Export(tables, filePath, options);
        }

        /// <summary>
        /// Exports one worksheet per table. Sheet name: options.SheetName (first sheet only if set),
        /// otherwise table.Title, otherwise "Export".
        /// </summary>
        public void Export(IList<ExportTable> tables, string filePath)
        {
            Export(tables, filePath, new ExcelExportOptions());
        }

        public void Export(IList<ExportTable> tables, string filePath, ExcelExportOptions options)
        {
            if (tables == null)
            {
                throw new ArgumentNullException(nameof(tables));
            }

            if (tables.Count == 0)
            {
                throw new ArgumentException("At least one export table is required.", nameof(tables));
            }

            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("File path cannot be empty.", nameof(filePath));
            }

            if (options == null)
            {
                options = new ExcelExportOptions();
            }

            using (XLWorkbook workbook = new XLWorkbook())
            {
                HashSet<string> usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                for (int tableIndex = 0; tableIndex < tables.Count; tableIndex++)
                {
                    ExportTable table = tables[tableIndex];
                    if (table == null)
                    {
                        continue;
                    }

                    string preferredName;
                    if (tableIndex == 0 && !string.IsNullOrWhiteSpace(options.SheetName))
                    {
                        preferredName = options.SheetName;
                    }
                    else if (!string.IsNullOrWhiteSpace(table.Title))
                    {
                        preferredName = table.Title;
                    }
                    else
                    {
                        preferredName = "Export";
                    }

                    string worksheetName = GetUniqueWorksheetName(preferredName, usedNames);
                    usedNames.Add(worksheetName);

                    IXLWorksheet worksheet = workbook.Worksheets.Add(worksheetName);
                    WriteTableToWorksheet(worksheet, table, options);
                }

                if (workbook.Worksheets.Count == 0)
                {
                    throw new InvalidOperationException("No worksheets were created for export.");
                }

                workbook.SaveAs(filePath);
            }
        }

        private static void WriteTableToWorksheet(IXLWorksheet worksheet, ExportTable table, ExcelExportOptions options)
        {
            int columnCount = table.Columns.Count;
            if (columnCount <= 0)
            {
                return;
            }

            for (int columnIndex = 0; columnIndex < columnCount; columnIndex++)
            {
                ExportColumn column = table.Columns[columnIndex];
                IXLCell headerCell = worksheet.Cell(1, columnIndex + 1);
                headerCell.Value = column.Header ?? string.Empty;

                if (options.StyleHeader)
                {
                    headerCell.Style.Font.Bold = true;
                    headerCell.Style.Fill.BackgroundColor = XLColor.LightGray;
                }
            }

            for (int rowIndex = 0; rowIndex < table.Rows.Count; rowIndex++)
            {
                ExportRow exportRow = table.Rows[rowIndex];
                if (exportRow == null)
                {
                    continue;
                }

                for (int columnIndex = 0; columnIndex < columnCount; columnIndex++)
                {
                    ExportColumn column = table.Columns[columnIndex];
                    IXLCell cell = worksheet.Cell(rowIndex + 2, columnIndex + 1);
                    WriteCellValue(cell, exportRow, column.Key, options);

                    if (options.AlignTop)
                    {
                        cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
                    }
                }
            }

            if (options.UseAutoFilter)
            {
                int lastRow = table.Rows.Count > 0 ? table.Rows.Count + 1 : 1;
                worksheet.Range(1, 1, lastRow, columnCount).SetAutoFilter();
            }

            if (options.FreezeTopRow)
            {
                worksheet.SheetView.FreezeRows(1);
            }

            ApplyWrapText(worksheet, table, options);

            if (options.AdjustColumnsToContents)
            {
                worksheet.Columns().AdjustToContents();
                if (options.MaxColumnWidth.HasValue && options.MaxColumnWidth.Value > 0d)
                {
                    double maxWidth = options.MaxColumnWidth.Value;
                    for (int columnIndex = 1; columnIndex <= columnCount; columnIndex++)
                    {
                        IXLColumn col = worksheet.Column(columnIndex);
                        if (col.Width > maxWidth)
                        {
                            col.Width = maxWidth;
                        }
                    }
                }
            }
            else if (options.DefaultColumnWidth.HasValue && options.DefaultColumnWidth.Value > 0d)
            {
                worksheet.Columns().Width = options.DefaultColumnWidth.Value;
            }
        }

        private static void WriteCellValue(IXLCell cell, ExportRow exportRow, string key, ExcelExportOptions options)
        {
            object typed;
            if (exportRow.TryGetTypedValue(key, out typed) && typed != null)
            {
                if (typed is bool)
                {
                    cell.Value = (bool)typed;
                    return;
                }

                if (typed is int)
                {
                    cell.Value = (int)typed;
                    cell.Style.NumberFormat.Format = "0";
                    return;
                }

                if (typed is long)
                {
                    cell.Value = (long)typed;
                    cell.Style.NumberFormat.Format = "0";
                    return;
                }

                if (typed is double)
                {
                    cell.Value = (double)typed;
                    return;
                }

                if (typed is float)
                {
                    cell.Value = (float)typed;
                    return;
                }

                if (typed is decimal)
                {
                    cell.Value = (decimal)typed;
                    return;
                }

                if (typed is DateTime)
                {
                    cell.Value = (DateTime)typed;
                    cell.Style.DateFormat.Format = "yyyy-mm-dd hh:mm:ss";
                    return;
                }
            }

            if (ShouldWriteAsText(options, key))
            {
                string text = exportRow.GetValue(key);
                cell.DataType = XLDataType.Text;
                cell.SetValue(text ?? string.Empty);
                cell.Style.NumberFormat.Format = "@";
                return;
            }

            cell.Value = exportRow.GetValue(key);
        }

        private static bool ShouldWriteAsText(ExcelExportOptions options, string key)
        {
            if (options == null || options.TextColumnKeys == null || string.IsNullOrEmpty(key))
            {
                return false;
            }

            for (int index = 0; index < options.TextColumnKeys.Count; index++)
            {
                if (string.Equals(options.TextColumnKeys[index], key, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static void ApplyWrapText(IXLWorksheet worksheet, ExportTable table, ExcelExportOptions options)
        {
            if (options.WrapTextColumnKeys == null || options.WrapTextColumnKeys.Count == 0)
            {
                return;
            }

            HashSet<string> wrapKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < options.WrapTextColumnKeys.Count; i++)
            {
                string key = options.WrapTextColumnKeys[i];
                if (!string.IsNullOrWhiteSpace(key))
                {
                    wrapKeys.Add(key.Trim());
                }
            }

            if (wrapKeys.Count == 0)
            {
                return;
            }

            int lastRow = table.Rows.Count > 0 ? table.Rows.Count + 1 : 1;
            for (int columnIndex = 0; columnIndex < table.Columns.Count; columnIndex++)
            {
                ExportColumn column = table.Columns[columnIndex];
                if (column == null || string.IsNullOrEmpty(column.Key) || !wrapKeys.Contains(column.Key))
                {
                    continue;
                }

                worksheet.Range(1, columnIndex + 1, lastRow, columnIndex + 1).Style.Alignment.WrapText = true;
            }
        }

        private static string GetUniqueWorksheetName(string preferredName, HashSet<string> usedNames)
        {
            string baseName = GetSafeWorksheetName(preferredName);
            if (!usedNames.Contains(baseName))
            {
                return baseName;
            }

            for (int suffix = 2; suffix < 1000; suffix++)
            {
                string candidate = GetSafeWorksheetName(baseName + " " + suffix.ToString(CultureInfo.InvariantCulture));
                if (!usedNames.Contains(candidate))
                {
                    return candidate;
                }
            }

            return GetSafeWorksheetName(baseName + " X");
        }

        private static string GetSafeWorksheetName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return "Export";
            }

            StringBuilder builder = new StringBuilder();
            foreach (char character in name.Trim())
            {
                if (IsInvalidWorksheetCharacter(character))
                {
                    continue;
                }

                builder.Append(character);
            }

            string safeName = builder.ToString().Trim();
            if (string.IsNullOrEmpty(safeName))
            {
                return "Export";
            }

            if (safeName.Length > 31)
            {
                safeName = safeName.Substring(0, 31);
            }

            return safeName;
        }

        private static bool IsInvalidWorksheetCharacter(char character)
        {
            for (int index = 0; index < InvalidWorksheetCharacters.Length; index++)
            {
                if (InvalidWorksheetCharacters[index] == character)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
