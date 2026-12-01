using System;
using System.Collections.Generic;
using RevitAPI_FamilyRenamerV02.R22.Models;
using ZimovetsPluginLibrary.Parameters.Import.Models;

namespace RevitAPI_FamilyRenamerV02.R22.Services
{
    public class ImportTableMapper
    {
        public List<CsvFamilyRenameItem> MapFamilyImportTable(ImportTable table)
        {
            var items = new List<CsvFamilyRenameItem>();
            if (table == null || table.Rows == null)
            {
                return items;
            }

            foreach (ImportRow importRow in table.Rows)
            {
                if (importRow == null)
                {
                    continue;
                }

                items.Add(new CsvFamilyRenameItem
                {
                    FamilyId = ParseLong(GetFirstPresentRowValue(importRow, table, "FamilyId")),
                    OldFamilyName = GetFirstPresentRowValue(importRow, table, "OldFamilyName", "Family Name"),
                    NewFamilyName = GetFirstPresentRowValue(importRow, table, "NewFamilyName", "New Family Name"),
                    Category = GetRowValue(importRow, table, "Category"),
                    CountInModel = ParseInt(GetFirstPresentRowValue(importRow, table, "CountInModel", "Count")),
                    IsUsed = GetRowValue(importRow, table, "IsUsed")
                });
            }

            return items;
        }

        public List<MappingCsvItem> MapMappingImportTable(ImportTable table)
        {
            var items = new List<MappingCsvItem>();
            if (table == null || table.Rows == null)
            {
                return items;
            }

            foreach (ImportRow importRow in table.Rows)
            {
                if (importRow == null)
                {
                    continue;
                }

                items.Add(new MappingCsvItem
                {
                    Count = ParseInt(GetRowValue(importRow, table, "Count")),
                    Category = GetRowValue(importRow, table, "Category"),
                    Family = GetFirstPresentRowValue(importRow, table, "Family", "Family Name"),
                    Type = GetFirstPresentRowValue(importRow, table, "Type", "Type Name"),
                    NewFamilyName = GetFirstPresentRowValue(importRow, table, "New Family Name", "NewFamilyName"),
                    NewTypeName = GetFirstPresentRowValue(importRow, table, "New Type Name", "NewTypeName")
                });
            }

            return items;
        }

        private static string GetFirstPresentRowValue(ImportRow row, ImportTable table, params string[] columnNames)
        {
            if (columnNames == null)
            {
                return string.Empty;
            }

            foreach (string columnName in columnNames)
            {
                string value;
                if (TryGetRowValue(row, table, columnName, out value))
                {
                    return value;
                }
            }

            return string.Empty;
        }

        private static string GetRowValue(ImportRow row, ImportTable table, string columnName)
        {
            string value;
            if (TryGetRowValue(row, table, columnName, out value))
            {
                return value;
            }

            return string.Empty;
        }

        private static bool TryGetRowValue(ImportRow row, ImportTable table, string columnName, out string value)
        {
            value = string.Empty;
            if (row == null || string.IsNullOrEmpty(columnName))
            {
                return false;
            }

            if (table != null && table.Columns != null)
            {
                foreach (ImportColumn column in table.Columns)
                {
                    if (column == null || string.IsNullOrEmpty(column.Name))
                    {
                        continue;
                    }

                    if (string.Equals(column.Name, columnName, StringComparison.OrdinalIgnoreCase))
                    {
                        value = NormalizeCellValue(row.GetValue(column.Name));
                        return true;
                    }
                }
            }

            foreach (KeyValuePair<string, string> entry in row.Values)
            {
                if (string.Equals(entry.Key, columnName, StringComparison.OrdinalIgnoreCase))
                {
                    value = NormalizeCellValue(entry.Value);
                    return true;
                }
            }

            return false;
        }

        private static string NormalizeCellValue(string value)
        {
            return value == null ? string.Empty : value.Trim();
        }

        private static long ParseLong(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return 0;
            }

            long parsedValue;
            return long.TryParse(value.Trim(), out parsedValue) ? parsedValue : 0;
        }

        private static int ParseInt(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return 0;
            }

            int parsedValue;
            return int.TryParse(value.Trim(), out parsedValue) ? parsedValue : 0;
        }
    }
}
