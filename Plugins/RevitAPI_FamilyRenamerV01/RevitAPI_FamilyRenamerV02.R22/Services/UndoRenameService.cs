using System.Collections.Generic;
using Autodesk.Revit.DB;
using RevitAPI_FamilyRenamerV02.R22.Models;

namespace RevitAPI_FamilyRenamerV02.R22.Services
{
    public class UndoRenameService
    {
        public int Undo(Document doc, IList<RenameHistoryItem> history)
        {
            if (history == null || history.Count == 0)
            {
                return 0;
            }

            int restoredCount = 0;

            using (Transaction transaction = new Transaction(doc, "Undo Rename Families"))
            {
                transaction.Start();

                foreach (RenameHistoryItem item in history)
                {
                    if (item.FamilyId == null)
                    {
                        continue;
                    }

                    Element element = doc.GetElement(item.FamilyId);
                    Family family = element as Family;
                    if (family == null)
                    {
                        continue;
                    }

                    string currentName = family.Name ?? string.Empty;
                    string expectedNewName = item.NewFamilyName ?? string.Empty;
                    if (!string.Equals(currentName, expectedNewName, System.StringComparison.Ordinal))
                    {
                        continue;
                    }

                    family.Name = item.OldFamilyName ?? string.Empty;
                    restoredCount++;
                }

                transaction.Commit();
            }

            return restoredCount;
        }
    }
}
