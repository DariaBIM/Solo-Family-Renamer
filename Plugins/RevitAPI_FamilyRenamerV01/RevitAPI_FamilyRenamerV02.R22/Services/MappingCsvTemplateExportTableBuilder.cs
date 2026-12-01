using System.Collections.Generic;
using RevitAPI_FamilyRenamerV02.R22.Models;
using ZimovetsPluginLibrary.Parameters.Export.Models;

namespace RevitAPI_FamilyRenamerV02.R22.Services
{
    public class MappingCsvTemplateExportTableBuilder
    {
        public ExportTable BuildMappingCsvTemplate(IEnumerable<MappingRenameRow> rows, string projectName)
        {
            ExportTable table = new ExportTable();
            table.Title = "Mapping CSV Template";
            table.ProjectName = projectName ?? string.Empty;

            table.Columns.Add(new ExportColumn("Count", "Count"));
            table.Columns.Add(new ExportColumn("Category", "Category"));
            table.Columns.Add(new ExportColumn("Family", "Family"));
            table.Columns.Add(new ExportColumn("Type", "Type"));
            table.Columns.Add(new ExportColumn("NewFamilyName", "New Family Name"));
            table.Columns.Add(new ExportColumn("NewTypeName", "New Type Name"));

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
                exportRow.SetValue("Count", row.CountInModel.ToString());
                exportRow.SetValue("Category", row.CategoryName ?? string.Empty);
                exportRow.SetValue("Family", row.FamilyName ?? string.Empty);
                exportRow.SetValue("Type", row.TypeName ?? string.Empty);
                exportRow.SetValue("NewFamilyName", row.NewFamilyName ?? string.Empty);
                exportRow.SetValue("NewTypeName", row.NewTypeName ?? string.Empty);
                table.Rows.Add(exportRow);
            }

            return table;
        }
    }
}
