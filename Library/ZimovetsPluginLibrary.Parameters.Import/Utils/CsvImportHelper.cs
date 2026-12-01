using System;
using System.Collections.Generic;
using System.Text;

namespace ZimovetsPluginLibrary.Parameters.Import.Utils
{
    public static class CsvImportHelper
    {
        public static char DetectSeparator(string line)
        {
            if (string.IsNullOrEmpty(line))
            {
                return ';';
            }

            return line.IndexOf(';') >= 0 ? ';' : ',';
        }

        public static int GetFirstNonEmptyLineIndex(string[] lines)
        {
            if (lines == null)
            {
                return -1;
            }

            for (int index = 0; index < lines.Length; index++)
            {
                if (!string.IsNullOrWhiteSpace(lines[index]))
                {
                    return index;
                }
            }

            return -1;
        }

        public static List<string> SplitCsvLine(string line, char separator)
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

        public static int GetColumnIndex(IList<string> headers, string columnName)
        {
            if (headers == null || string.IsNullOrEmpty(columnName))
            {
                return -1;
            }

            for (int index = 0; index < headers.Count; index++)
            {
                if (string.Equals(headers[index], columnName, StringComparison.OrdinalIgnoreCase))
                {
                    return index;
                }
            }

            return -1;
        }

        public static string NormalizeValue(IList<string> cells, int index)
        {
            if (index < 0 || cells == null || index >= cells.Count)
            {
                return string.Empty;
            }

            string value = cells[index];
            return value == null ? string.Empty : value.Trim();
        }

        public static bool IsEmptyDataRow(IList<string> cells)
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
    }
}
