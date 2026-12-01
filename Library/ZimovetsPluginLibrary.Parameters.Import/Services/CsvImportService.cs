using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ZimovetsPluginLibrary.Parameters.Import.Models;
using ZimovetsPluginLibrary.Parameters.Import.Options;
using ZimovetsPluginLibrary.Parameters.Import.Utils;

namespace ZimovetsPluginLibrary.Parameters.Import.Services
{
    public class CsvImportService
    {
        public ImportTable Import(string filePath, CsvImportOptions options)
        {
            ImportTable table = new ImportTable();

            if (options == null)
            {
                options = new CsvImportOptions();
            }

            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                return table;
            }

            string[] lines = File.ReadAllLines(filePath, Encoding.UTF8);
            if (lines.Length == 0)
            {
                return table;
            }

            int firstNonEmptyLineIndex = CsvImportHelper.GetFirstNonEmptyLineIndex(lines);
            if (firstNonEmptyLineIndex < 0)
            {
                return table;
            }

            string firstLine = lines[firstNonEmptyLineIndex];
            char separator = options.AutoDetectSeparator
                ? CsvImportHelper.DetectSeparator(firstLine)
                : options.Separator;

            int dataStartIndex = firstNonEmptyLineIndex;

            if (options.AutoDetectHeader)
            {
                List<string> headerCells = CsvImportHelper.SplitCsvLine(firstLine, separator);
                for (int columnIndex = 0; columnIndex < headerCells.Count; columnIndex++)
                {
                    table.Columns.Add(new ImportColumn
                    {
                        Name = headerCells[columnIndex],
                        Index = columnIndex
                    });
                }

                dataStartIndex = firstNonEmptyLineIndex + 1;
            }

            for (int lineIndex = dataStartIndex; lineIndex < lines.Length; lineIndex++)
            {
                string line = lines[lineIndex];
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                List<string> cells = CsvImportHelper.SplitCsvLine(line, separator);
                if (CsvImportHelper.IsEmptyDataRow(cells))
                {
                    continue;
                }

                if (!options.AutoDetectHeader)
                {
                    EnsurePositionalColumns(table, cells.Count);
                }

                ImportRow row = new ImportRow();
                for (int cellIndex = 0; cellIndex < cells.Count; cellIndex++)
                {
                    string columnName = GetColumnName(table, cellIndex);
                    row.SetValue(columnName, CsvImportHelper.NormalizeValue(cells, cellIndex));
                }

                table.Rows.Add(row);
            }

            return table;
        }

        private static void EnsurePositionalColumns(ImportTable table, int cellCount)
        {
            while (table.Columns.Count < cellCount)
            {
                int columnIndex = table.Columns.Count;
                table.Columns.Add(new ImportColumn
                {
                    Name = "Column" + (columnIndex + 1),
                    Index = columnIndex
                });
            }
        }

        private static string GetColumnName(ImportTable table, int cellIndex)
        {
            if (cellIndex < table.Columns.Count)
            {
                return table.Columns[cellIndex].Name;
            }

            return "Column" + (cellIndex + 1);
        }
    }
}
