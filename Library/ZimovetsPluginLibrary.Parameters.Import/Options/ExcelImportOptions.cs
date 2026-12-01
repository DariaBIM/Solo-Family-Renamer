namespace ZimovetsPluginLibrary.Parameters.Import.Options
{
    public class ExcelImportOptions
    {
        public ExcelImportOptions()
        {
            SheetName = null;
            FirstRowIsHeader = true;
        }

        public string SheetName { get; set; }

        public bool FirstRowIsHeader { get; set; }
    }
}
