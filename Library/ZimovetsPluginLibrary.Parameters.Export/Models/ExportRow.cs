using System.Collections.Generic;
using System.Globalization;

namespace ZimovetsPluginLibrary.Parameters.Export.Models
{
    public class ExportRow
    {
        public Dictionary<string, string> Values { get; private set; }

        private readonly Dictionary<string, object> _typedValues;

        public ExportRow()
        {
            Values = new Dictionary<string, string>();
            _typedValues = new Dictionary<string, object>();
        }

        public void SetValue(string key, string value)
        {
            if (Values.ContainsKey(key))
            {
                Values[key] = value ?? string.Empty;
            }
            else
            {
                Values.Add(key, value ?? string.Empty);
            }

            if (_typedValues.ContainsKey(key))
            {
                _typedValues.Remove(key);
            }
        }

        /// <summary>
        /// Stores a typed Excel cell value (bool, int, long, double, DateTime, …)
        /// and a string fallback for CSV/HTML exporters.
        /// </summary>
        public void SetValue(string key, object value)
        {
            if (value == null)
            {
                SetValue(key, string.Empty);
                return;
            }

            if (value is string)
            {
                SetValue(key, (string)value);
                return;
            }

            string text = FormatTypedAsText(value);
            if (Values.ContainsKey(key))
            {
                Values[key] = text;
            }
            else
            {
                Values.Add(key, text);
            }

            _typedValues[key] = value;
        }

        public string GetValue(string key)
        {
            if (Values.ContainsKey(key))
            {
                return Values[key];
            }

            return string.Empty;
        }

        public bool TryGetTypedValue(string key, out object value)
        {
            return _typedValues.TryGetValue(key, out value);
        }

        private static string FormatTypedAsText(object value)
        {
            if (value is bool)
            {
                return (bool)value ? "TRUE" : "FALSE";
            }

            if (value is double)
            {
                return ((double)value).ToString("G", CultureInfo.InvariantCulture);
            }

            if (value is float)
            {
                return ((float)value).ToString("G", CultureInfo.InvariantCulture);
            }

            if (value is decimal)
            {
                return ((decimal)value).ToString(CultureInfo.InvariantCulture);
            }

            return string.Format(CultureInfo.InvariantCulture, "{0}", value);
        }
    }
}
