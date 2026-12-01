using System.Collections.Generic;
using RevitAPI_FamilyRenamerV02.R22.Models;
using ZimovetsPluginLibrary.Parameters.Export.Models;

namespace RevitAPI_FamilyRenamerV02.R22.Services
{
    public class FamilyCsvTemplateExportTableBuilder
    {
        public ExportTable BuildFamilyCsvTemplate(IEnumerable<FamilyRenameRow> rows, string projectName)
        {
            ExportTable table = new ExportTable();
            table.Title = "Families CSV Template";
            table.ProjectName = projectName ?? string.Empty;

            table.Columns.Add(new ExportColumn("FamilyId", "FamilyId"));
            table.Columns.Add(new ExportColumn("OldFamilyName", "OldFamilyName"));
            table.Columns.Add(new ExportColumn("NewFamilyName", "NewFamilyName"));
            table.Columns.Add(new ExportColumn("Category", "Category"));
            table.Columns.Add(new ExportColumn("CountInModel", "CountInModel"));
            table.Columns.Add(new ExportColumn("IsUsed", "IsUsed"));

            if (rows == null)
            {
                return table;
            }

            foreach (FamilyRenameRow row in rows)
            {
                if (row == null)
                {
                    continue;
                }

#if REVIT2024_OR_GREATER
                long familyIdValue = row.FamilyId != null ? row.FamilyId.Value : 0L;
#else
                long familyIdValue = row.FamilyId != null ? row.FamilyId.IntegerValue : 0L;
#endif

                ExportRow exportRow = new ExportRow();
                exportRow.SetValue("FamilyId", familyIdValue.ToString());
                exportRow.SetValue("OldFamilyName", row.FamilyName ?? string.Empty);
                exportRow.SetValue("NewFamilyName", row.NewFamilyName ?? string.Empty);
                exportRow.SetValue("Category", row.CategoryName ?? string.Empty);
                exportRow.SetValue("CountInModel", row.CountInModel.ToString());
                exportRow.SetValue("IsUsed", row.CountInModel > 0 ? "Yes" : "No");
                table.Rows.Add(exportRow);
            }

            return table;
        }
    }
}
