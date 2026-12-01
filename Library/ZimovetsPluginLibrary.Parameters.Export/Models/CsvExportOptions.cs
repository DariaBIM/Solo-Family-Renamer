namespace ZimovetsPluginLibrary.Parameters.Export.Models
{
    public class CsvExportOptions
    {
        public CsvExportOptions()
        {
            Separator = ';';
            WriteBom = false;
            SanitizeFormulas = false;
            WriteBlankLineBetweenTables = true;
        }

        public char Separator { get; set; }

        /// <summary>UTF-8 with BOM when true.</summary>
        public bool WriteBom { get; set; }

        /// <summary>
        /// When true, text cells starting with = + - @ are prefixed with apostrophe.
        /// Typed numeric / bool / date cells are not altered.
        /// </summary>
        public bool SanitizeFormulas { get; set; }

        /// <summary>Insert an empty line between consecutive tables (metadata + results).</summary>
        public bool WriteBlankLineBetweenTables { get; set; }
    }
}
