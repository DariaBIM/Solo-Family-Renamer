using System;

namespace ZimovetsPluginLibrary.Parameters.Export.Models
{
    public class ExportColumn
    {
        public string Header { get; set; }
        public string Key { get; set; }

        public ExportColumn()
        {
            Header = string.Empty;
            Key = string.Empty;
        }

        public ExportColumn(string key, string header)
        {
            Key = key;
            Header = header;
        }
    }
}
