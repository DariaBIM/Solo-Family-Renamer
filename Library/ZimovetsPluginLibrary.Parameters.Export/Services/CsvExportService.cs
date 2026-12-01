using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using ZimovetsPluginLibrary.Parameters.Export.Models;
using ZimovetsPluginLibrary.Parameters.Export.Utils;

namespace ZimovetsPluginLibrary.Parameters.Export.Services
{
    public class CsvExportService
    {
        public void Export(ExportTable table, string filePath)
        {
            Export(table, filePath, new CsvExportOptions());
        }

        public void Export(ExportTable table, string filePath, CsvExportOptions options)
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
        /// Writes one or more tables sequentially (streaming). Optional blank line between tables.
        /// </summary>
        public void Export(IList<ExportTable> tables, string filePath)
        {
            Export(tables, filePath, new CsvExportOptions());
        }

        public void Export(IList<ExportTable> tables, string filePath, CsvExportOptions options)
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
                options = new CsvExportOptions();
            }

            Encoding encoding = new UTF8Encoding(options.WriteBom);
            using (StreamWriter writer = new StreamWriter(filePath, false, encoding))
            {
                bool wroteAny = false;
                for (int tableIndex = 0; tableIndex < tables.Count; tableIndex++)
                {
                    ExportTable table = tables[tableIndex];
                    if (table == null)
                    {
                        continue;
                    }

                    if (wroteAny && options.WriteBlankLineBetweenTables)
                    {
                        writer.WriteLine();
                    }

                    WriteTable(writer, table, options);
                    wroteAny = true;
                }

                if (!wroteAny)
                {
                    throw new InvalidOperationException("No CSV tables were written.");
                }

                writer.Flush();
            }
        }

        private static void WriteTable(StreamWriter writer, ExportTable table, CsvExportOptions options)
        {
            char separator = options.Separator;
            string separatorText = separator.ToString();

            if (table.Columns == null || table.Columns.Count == 0)
            {
                return;
            }

            List<string> headers = new List<string>(table.Columns.Count);
            for (int i = 0; i < table.Columns.Count; i++)
            {
                ExportColumn column = table.Columns[i];
                string header = column != null ? column.Header : string.Empty;
                headers.Add(FormatCell(header, null, separator, options.SanitizeFormulas));
            }

            writer.WriteLine(string.Join(separatorText, headers));

            if (table.Rows == null)
            {
                return;
            }

            for (int rowIndex = 0; rowIndex < table.Rows.Count; rowIndex++)
            {
                ExportRow row = table.Rows[rowIndex];
                List<string> values = new List<string>(table.Columns.Count);

                for (int columnIndex = 0; columnIndex < table.Columns.Count; columnIndex++)
                {
                    ExportColumn column = table.Columns[columnIndex];
                    string key = column != null ? column.Key : string.Empty;
                    object typed;
                    string text;
                    if (row != null && row.TryGetTypedValue(key, out typed) && typed != null)
                    {
                        text = FormatTypedValueForCsv(typed);
                        values.Add(FormatCell(text, typed, separator, options.SanitizeFormulas));
                    }
                    else
                    {
                        text = row != null ? row.GetValue(key) : string.Empty;
                        values.Add(FormatCell(text, null, separator, options.SanitizeFormulas));
                    }
                }

                writer.WriteLine(string.Join(separatorText, values));
            }
        }

        private static string FormatTypedValueForCsv(object typed)
        {
            if (typed is bool)
            {
                return (bool)typed ? "True" : "False";
            }

            if (typed is int)
            {
                return ((int)typed).ToString(CultureInfo.InvariantCulture);
            }

            if (typed is long)
            {
                return ((long)typed).ToString(CultureInfo.InvariantCulture);
            }

            if (typed is double)
            {
                return ((double)typed).ToString("0.############################", CultureInfo.InvariantCulture);
            }

            if (typed is float)
            {
                return ((float)typed).ToString("0.############################", CultureInfo.InvariantCulture);
            }

            if (typed is decimal)
            {
                return ((decimal)typed).ToString(CultureInfo.InvariantCulture);
            }

            if (typed is DateTime)
            {
                return ((DateTime)typed).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            }

            return string.Format(CultureInfo.InvariantCulture, "{0}", typed);
        }

        private static string FormatCell(string text, object typed, char separator, bool sanitizeFormulas)
        {
            string value = text ?? string.Empty;

            bool isNumericOrBoolOrDate = typed is bool
                || typed is int
                || typed is long
                || typed is double
                || typed is float
                || typed is decimal
                || typed is DateTime;

            if (sanitizeFormulas && !isNumericOrBoolOrDate)
            {
                value = ExportTextHelper.SanitizeCsvFormulaInjection(value);
            }

            return ExportTextHelper.EscapeCsv(value, separator);
        }
    }
}
