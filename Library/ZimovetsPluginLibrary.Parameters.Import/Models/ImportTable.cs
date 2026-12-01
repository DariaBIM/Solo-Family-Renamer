using System.Collections.Generic;

namespace ZimovetsPluginLibrary.Parameters.Import.Models
{
    public class ImportTable
    {
        public string Title { get; set; }

        public string SheetName { get; set; }

        public List<ImportColumn> Columns { get; }

        public List<ImportRow> Rows { get; }

        public ImportTable()
        {
            Columns = new List<ImportColumn>();
            Rows = new List<ImportRow>();
        }
    }
}
