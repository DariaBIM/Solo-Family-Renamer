using System.Collections.Generic;

namespace ZimovetsPluginLibrary.Parameters.Import.Models
{
    public class ImportRow
    {
        public Dictionary<string, string> Values { get; }

        public ImportRow()
        {
            Values = new Dictionary<string, string>();
        }

        public string GetValue(string columnName)
        {
            if (Values.ContainsKey(columnName))
            {
                return Values[columnName];
            }

            return string.Empty;
        }

        public void SetValue(string columnName, string value)
        {
            if (Values.ContainsKey(columnName))
            {
                Values[columnName] = value ?? string.Empty;
            }
            else
            {
                Values.Add(columnName, value ?? string.Empty);
            }
        }
    }
}
