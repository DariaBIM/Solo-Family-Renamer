using System.Collections.Generic;

namespace ZimovetsPluginLibrary.Parameters.Export.Models
{
    public class ExportTable
    {
        public string Title { get; set; }
        public string ProjectName { get; set; }
        public List<ExportColumn> Columns { get; private set; }
        public List<ExportRow> Rows { get; private set; }

        public ExportTable()
        {
            Title = string.Empty;
            ProjectName = string.Empty;
            Columns = new List<ExportColumn>();
            Rows = new List<ExportRow>();
        }
    }
}
