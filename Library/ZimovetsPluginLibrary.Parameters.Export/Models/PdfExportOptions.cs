namespace ZimovetsPluginLibrary.Parameters.Export.Models
{
    public class PdfExportOptions
    {
        public PdfExportOptions()
        {
            Title = "Export";
            Subtitle = string.Empty;
            ModeLabel = string.Empty;
            FontFamilyName = "Arial";
            LandscapeForResults = true;
            IncludeResultsTable = false;
            FooterLeft = string.Empty;
        }

        public string Title { get; set; }

        public string Subtitle { get; set; }

        /// <summary>e.g. Summary / Checked Rows / All Results</summary>
        public string ModeLabel { get; set; }

        public string FontFamilyName { get; set; }

        public bool LandscapeForResults { get; set; }

        public bool IncludeResultsTable { get; set; }

        public string FooterLeft { get; set; }
    }
}
