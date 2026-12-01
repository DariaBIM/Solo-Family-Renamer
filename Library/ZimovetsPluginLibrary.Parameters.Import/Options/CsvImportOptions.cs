namespace ZimovetsPluginLibrary.Parameters.Import.Options
{
    public class CsvImportOptions
    {
        public CsvImportOptions()
        {
            Separator = ';';
            HasHeader = true;
            AutoDetectSeparator = true;
            AutoDetectHeader = true;
        }

        public char Separator { get; set; }

        public bool HasHeader { get; set; }

        public bool AutoDetectSeparator { get; set; }

        public bool AutoDetectHeader { get; set; }
    }
}
