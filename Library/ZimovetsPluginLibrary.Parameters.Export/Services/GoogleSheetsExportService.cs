using System;
using ZimovetsPluginLibrary.Parameters.Export.Models;
using ZimovetsPluginLibrary.Parameters.Export.Options;

namespace ZimovetsPluginLibrary.Parameters.Export.Services
{
    public class GoogleSheetsExportService
    {
        public void Export(ExportTable table, GoogleSheetsExportOptions options)
        {
            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            throw new NotImplementedException("Google Sheets export is not implemented yet.");
        }

        public void Export(ExportTable table, string spreadsheetId, string sheetName)
        {
            GoogleSheetsExportOptions options = new GoogleSheetsExportOptions
            {
                SpreadsheetId = spreadsheetId,
                SheetName = sheetName
            };

            Export(table, options);
        }
    }
}
