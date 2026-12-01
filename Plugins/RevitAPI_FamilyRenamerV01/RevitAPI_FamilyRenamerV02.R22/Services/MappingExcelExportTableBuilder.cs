using System.Collections.Generic;
using RevitAPI_FamilyRenamerV02.R22.Models;
using ZimovetsPluginLibrary.Parameters.Export.Models;

namespace RevitAPI_FamilyRenamerV02.R22.Services
{
    public class MappingExcelExportTableBuilder
    {
        public ExportTable BuildCurrentMappingTable(IEnumerable<MappingRenameRow> rows, string projectName)
        {
            ExportTable table = new ExportTable();
            table.Title = "Mapping Table";
            table.ProjectName = projectName ?? string.Empty;

            table.Columns.Add(new ExportColumn("Use", "Use"));
            table.Columns.Add(new ExportColumn("Count", "Count"));
            table.Columns.Add(new ExportColumn("Category", "Category"));
            table.Columns.Add(new ExportColumn("FamilyName", "Family Name"));
            table.Columns.Add(new ExportColumn("TypeName", "Type Name"));
            table.Columns.Add(new ExportColumn("NewFamilyName", "New Family Name"));
            table.Columns.Add(new ExportColumn("NewTypeName", "New Type Name"));
            table.Columns.Add(new ExportColumn("Status", "Status"));

            if (rows == null)
            {
                return table;
            }

            foreach (MappingRenameRow row in rows)
            {
                if (row == null)
                {
                    continue;
                }

                ExportRow exportRow = new ExportRow();
                exportRow.SetValue("Use", row.IsSelected ? "Yes" : "No");
                exportRow.SetValue("Count", row.CountInModel.ToString());
                exportRow.SetValue("Category", row.CategoryName ?? string.Empty);
                exportRow.SetValue("FamilyName", row.FamilyName ?? string.Empty);
                exportRow.SetValue("TypeName", row.TypeName ?? string.Empty);
                exportRow.SetValue("NewFamilyName", row.NewFamilyName ?? string.Empty);
                exportRow.SetValue("NewTypeName", row.NewTypeName ?? string.Empty);
                exportRow.SetValue("Status", row.Status ?? string.Empty);
                table.Rows.Add(exportRow);
            }

            return table;
        }
    }
}
