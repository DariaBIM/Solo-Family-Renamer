namespace ZimovetsPluginLibrary.Parameters.Export.Options
{
    public class GoogleSheetsExportOptions
    {
        public GoogleSheetsExportOptions()
        {
            SheetName = "Sheet1";
            Range = "A1";
            CreateNewSpreadsheet = false;
            ClearSheetBeforeWrite = true;
            IncludeHeaderRow = true;
        }

        public string SpreadsheetId { get; set; }

        public string SheetName { get; set; }

        public string Range { get; set; }

        public bool CreateNewSpreadsheet { get; set; }

        public bool ClearSheetBeforeWrite { get; set; }

        public bool IncludeHeaderRow { get; set; }
    }
}
