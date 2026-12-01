using System.Collections.Generic;

namespace ZimovetsPluginLibrary.Parameters.Export.Models
{
    public class ExcelExportOptions
    {
        public ExcelExportOptions()
        {
            SheetName = null;
            UseAutoFilter = true;
            FreezeTopRow = true;
            AdjustColumnsToContents = true;
            StyleHeader = true;
            AlignTop = true;
            WrapTextColumnKeys = new List<string>();
            TextColumnKeys = new List<string>();
            MaxColumnWidth = 60d;
            DefaultColumnWidth = null;
        }

        /// <summary>Optional override for the first worksheet name only.</summary>
        public string SheetName { get; set; }

        public bool UseAutoFilter { get; set; }

        public bool FreezeTopRow { get; set; }

        public bool AdjustColumnsToContents { get; set; }

        public bool StyleHeader { get; set; }

        /// <summary>Vertical alignment Top for data cells.</summary>
        public bool AlignTop { get; set; }

        /// <summary>Column keys that should wrap text.</summary>
        public List<string> WrapTextColumnKeys { get; set; }

        /// <summary>
        /// Column keys written as Excel text so values such as 5/8, 1/2, 01 and 0
        /// stay text when the workbook is opened and saved in Excel.
        /// </summary>
        public List<string> TextColumnKeys { get; set; }

        /// <summary>Cap width after AdjustToContents (characters).</summary>
        public double? MaxColumnWidth { get; set; }

        /// <summary>Used when AdjustColumnsToContents is false.</summary>
        public double? DefaultColumnWidth { get; set; }
    }
}
