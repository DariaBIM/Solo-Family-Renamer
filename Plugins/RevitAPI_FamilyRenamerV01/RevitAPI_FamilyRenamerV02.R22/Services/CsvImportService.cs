using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using RevitAPI_FamilyRenamerV02.R22.Models;

namespace RevitAPI_FamilyRenamerV02.R22.Services
{
    public class CsvImportService
    {
        public List<CsvFamilyRenameItem> ImportFamilyRenameCsv(string filePath)
        {
            var items = new List<CsvFamilyRenameItem>();
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                return items;
            }

            string[] lines = File.ReadAllLines(filePath, Encoding.UTF8);
            if (lines.Length == 0)
            {
                return items;
            }

            int firstLineIndex = GetFirstNonEmptyLineIndex(lines);
            if (firstLineIndex < 0)
            {
                return items;
            }

            char separator = lines[firstLineIndex].IndexOf(';') >= 0 ? ';' : ',';
            List<string> headerCells = SplitCsvLine(lines[firstLineIndex], separator);
            bool hasHeader = IsHeaderRow(headerCells);

            int familyIdIndex = 0;
            int oldFamilyNameIndex = 1;
            int newFamilyNameIndex = 2;
            int categoryIndex = 3;
            int countInModelIndex = 4;
            int isUsedIndex = 5;
            int dataStartIndex = firstLineIndex;

            if (hasHeader)
            {
                familyIdIndex = GetColumnIndex(headerCells, "FamilyId");
                oldFamilyNameIndex = GetColumnIndex(headerCells, "OldFamilyName");
                newFamilyNameIndex = GetColumnIndex(headerCells, "NewFamilyName");
                categoryIndex = GetColumnIndex(headerCells, "Category");
                countInModelIndex = GetColumnIndex(headerCells, "CountInModel");
                isUsedIndex = GetColumnIndex(headerCells, "IsUsed");
                dataStartIndex = firstLineIndex + 1;
            }

            for (int lineIndex = dataStartIndex; lineIndex < lines.Length; lineIndex++)
            {
                string line = lines[lineIndex];
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                List<string> cells = SplitCsvLine(line, separator);
                if (IsEmptyDataRow(cells))
                {
                    continue;
                }

                items.Add(new CsvFamilyRenameItem
                {
                    FamilyId = ParseLong(GetCellValue(cells, familyIdIndex)),
                    OldFamilyName = GetCellValue(cells, oldFamilyNameIndex),
                    NewFamilyName = GetCellValue(cells, newFamilyNameIndex),
                    Category = GetCellValue(cells, categoryIndex),
                    CountInModel = ParseInt(GetCellValue(cells, countInModelIndex)),
                    IsUsed = GetCellValue(cells, isUsedIndex)
                });
            }

            return items;
        }

        private static int GetFirstNonEmptyLineIndex(string[] lines)
        {
            for (int index = 0; index < lines.Length; index++)
            {
                if (!string.IsNullOrWhiteSpace(lines[index]))
                {
                    return index;
                }
            }

            return -1;
        }

        private static bool IsHeaderRow(IList<string> cells)
        {
            bool hasFamilyId = false;
            bool hasOldFamilyName = false;

            foreach (string cell in cells)
            {
                if (string.Equals(cell, "FamilyId", StringComparison.OrdinalIgnoreCase))
                {
                    hasFamilyId = true;
                }

                if (string.Equals(cell, "OldFamilyName", StringComparison.OrdinalIgnoreCase))
                {
                    hasOldFamilyName = true;
                }
            }

            return hasFamilyId && hasOldFamilyName;
        }

        private static int GetColumnIndex(IList<string> headers, string columnName)
        {
            for (int index = 0; index < headers.Count; index++)
            {
                if (string.Equals(headers[index], columnName, StringComparison.OrdinalIgnoreCase))
                {
                    return index;
                }
            }

            return -1;
        }

        private static bool IsEmptyDataRow(IList<string> cells)
        {
            if (cells == null || cells.Count == 0)
            {
                return true;
            }

            foreach (string cell in cells)
            {
                if (!string.IsNullOrWhiteSpace(cell))
                {
                    return false;
                }
            }

            return true;
        }

        private static List<string> SplitCsvLine(string line, char separator)
        {
            var fields = new List<string>();
            if (line == null)
            {
                return fields;
            }

            var currentField = new StringBuilder();
            bool inQuotes = false;

            for (int characterIndex = 0; characterIndex < line.Length; characterIndex++)
            {
                char currentCharacter = line[characterIndex];
                if (inQuotes)
                {
                    if (currentCharacter == '"')
                    {
                        if (characterIndex + 1 < line.Length && line[characterIndex + 1] == '"')
                        {
                            currentField.Append('"');
                            characterIndex++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        currentField.Append(currentCharacter);
                    }
                }
                else if (currentCharacter == '"')
                {
                    inQuotes = true;
                }
                else if (currentCharacter == separator)
                {
                    fields.Add(currentField.ToString().Trim());
                    currentField.Clear();
                }
                else
                {
                    currentField.Append(currentCharacter);
                }
            }

            fields.Add(currentField.ToString().Trim());
            return fields;
        }

        private static string GetCellValue(IList<string> cells, int index)
        {
            if (index < 0 || index >= cells.Count)
            {
                return string.Empty;
            }

            string value = cells[index];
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
