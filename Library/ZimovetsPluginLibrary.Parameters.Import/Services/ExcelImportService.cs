using System;
using System.IO;
using ClosedXML.Excel;
using ZimovetsPluginLibrary.Parameters.Import.Models;
using ZimovetsPluginLibrary.Parameters.Import.Options;

namespace ZimovetsPluginLibrary.Parameters.Import.Services
{
    public class ExcelImportService
    {
        public ImportTable Import(string filePath)
        {
            return Import(filePath, new ExcelImportOptions());
        }

        public ImportTable Import(string filePath, ExcelImportOptions options)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("File path cannot be empty.", nameof(filePath));
            }

            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException("File not found.", filePath);
            }

            if (options == null)
            {
                options = new ExcelImportOptions();
            }

            using (XLWorkbook workbook = new XLWorkbook(filePath))
            {
                IXLWorksheet worksheet = GetWorksheet(workbook, options);
                return BuildImportTable(worksheet, options);
            }
        }

        private static IXLWorksheet GetWorksheet(XLWorkbook workbook, ExcelImportOptions options)
        {
            if (options.SheetName != null)
            {
                if (!workbook.Worksheets.Contains(options.SheetName))
                {
                    throw new ArgumentException(
                        string.Format("Worksheet '{0}' was not found.", options.SheetName),
                        nameof(options));
                }

                return workbook.Worksheet(options.SheetName);
            }

            return workbook.Worksheet(1);
        }

        private static ImportTable BuildImportTable(IXLWorksheet worksheet, ExcelImportOptions options)
        {
            ImportTable table = new ImportTable
            {
                Title = worksheet.Name,
                SheetName = worksheet.Name
            };

            IXLRange rangeUsed = worksheet.RangeUsed();
            if (rangeUsed == null)
            {
                return table;
            }

            int firstRowNumber = rangeUsed.FirstRow().RowNumber();
            int lastRowNumber = rangeUsed.LastRow().RowNumber();
            int lastColumnNumber = rangeUsed.LastColumn().ColumnNumber();
            int dataStartRowNumber = firstRowNumber;

            if (options.FirstRowIsHeader)
            {
                for (int columnNumber = 1; columnNumber <= lastColumnNumber; columnNumber++)
                {
                    table.Columns.Add(new ImportColumn
                    {
                        Name = worksheet.Cell(firstRowNumber, columnNumber).GetString().Trim(),
                        Index = columnNumber - 1
                    });
                }

                dataStartRowNumber = firstRowNumber + 1;
            }

            for (int rowNumber = dataStartRowNumber; rowNumber <= lastRowNumber; rowNumber++)
            {
                if (IsEmptyRow(worksheet, rowNumber, lastColumnNumber))
                {
                    continue;
                }

                int rowColumnCount = GetRowColumnCount(worksheet, rowNumber, lastColumnNumber);

                if (!options.FirstRowIsHeader)
                {
                    EnsurePositionalColumns(table, rowColumnCount);
                }

                ImportRow row = new ImportRow();
                int columnLimit = options.FirstRowIsHeader ? table.Columns.Count : rowColumnCount;

                for (int columnNumber = 1; columnNumber <= columnLimit; columnNumber++)
                {
                    string columnName = GetColumnName(table, columnNumber - 1);
                    string cellValue = worksheet.Cell(rowNumber, columnNumber).GetString().Trim();
                    row.SetValue(columnName, cellValue);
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

        private static string GetColumnName(ImportTable table, int columnIndex)
        {
            if (columnIndex < table.Columns.Count)
            {
                return table.Columns[columnIndex].Name;
            }

            return "Column" + (columnIndex + 1);
        }

        private static int GetRowColumnCount(IXLWorksheet worksheet, int rowNumber, int lastColumnNumber)
        {
            int rowColumnCount = 0;

            for (int columnNumber = 1; columnNumber <= lastColumnNumber; columnNumber++)
            {
                if (!string.IsNullOrWhiteSpace(worksheet.Cell(rowNumber, columnNumber).GetString()))
                {
                    rowColumnCount = columnNumber;
                }
            }

            return rowColumnCount;
        }

        private static bool IsEmptyRow(IXLWorksheet worksheet, int rowNumber, int lastColumnNumber)
        {
            for (int columnNumber = 1; columnNumber <= lastColumnNumber; columnNumber++)
            {
                if (!string.IsNullOrWhiteSpace(worksheet.Cell(rowNumber, columnNumber).GetString()))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
