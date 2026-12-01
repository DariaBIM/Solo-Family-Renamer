using ZimovetsPluginLibrary.Parameters.Export.Models;

namespace ZimovetsPluginLibrary.Parameters.Export.Options
{
    public static class CsvExportPresets
    {
        public static CsvExportOptions Default()
        {
            return new CsvExportOptions
            {
                Separator = ';',
                WriteBom = false
            };
        }

        public static CsvExportOptions GoogleSheets()
        {
            return new CsvExportOptions
            {
                Separator = ',',
                WriteBom = true,
                SanitizeFormulas = true,
                WriteBlankLineBetweenTables = true
            };
        }
    }
}
