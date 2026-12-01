using System;
using System.Text;

namespace ZimovetsPluginLibrary.Parameters.Export.Utils
{
    public static class ExportTextHelper
    {
        public static string EscapeCsv(string value)
        {
            return EscapeCsv(value, ';');
        }

        public static string EscapeCsv(string value, char separator)
        {
            if (value == null)
            {
                return string.Empty;
            }

            string result = value.Replace("\"", "\"\"");
            string separatorText = separator.ToString();

            if (result.Contains(separatorText)
                || result.Contains("\"")
                || result.Contains("\n")
                || result.Contains("\r"))
            {
                result = "\"" + result + "\"";
            }

            return result;
        }

        /// <summary>
        /// Prefix apostrophe when text could be interpreted as an Excel formula.
        /// Does not alter values that are already quoted-only numeric formatting concerns —
        /// caller should skip typed numeric cells.
        /// </summary>
        public static string SanitizeCsvFormulaInjection(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return value ?? string.Empty;
            }

            char first = value[0];
            if (first == '='
                || first == '+'
                || first == '-'
                || first == '@'
                || first == '\t'
                || first == '\r')
            {
                return "'" + value;
            }

            return value;
        }

        public static string EscapeHtml(string value)
        {
            if (value == null)
            {
                return string.Empty;
            }

            return System.Net.WebUtility.HtmlEncode(value);
        }
    }
}
