using System;
using System.Collections.Generic;
using Autodesk.Revit.DB;
using RevitAPI_FamilyRenamerV02.R22.Models;

namespace RevitAPI_FamilyRenamerV02.R22.Services
{
    public class MappingUndoRenameService
    {
        public MappingRenameResult Undo(Document doc, IList<MappingRenameHistoryItem> history)
        {
            var result = new MappingRenameResult();
            if (history == null || history.Count == 0)
            {
                return result;
            }

            using (Transaction transaction = new Transaction(doc, "Undo Mapping Rename"))
            {
                transaction.Start();

                foreach (MappingRenameHistoryItem item in history)
                {
                    if (!string.Equals(item.RenameKind, "Type", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (item.ElementId == null)
                    {
                        continue;
                    }

                    Element element = doc.GetElement(item.ElementId);
                    FamilySymbol symbol = element as FamilySymbol;
                    if (symbol == null)
                    {
                        continue;
                    }

                    string currentName = symbol.Name ?? string.Empty;
                    string expectedNewName = item.NewName ?? string.Empty;
                    if (!string.Equals(currentName, expectedNewName, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    symbol.Name = item.OldName ?? string.Empty;
                    result.RenamedTypesCount++;
                }

                foreach (MappingRenameHistoryItem item in history)
                {
                    if (!string.Equals(item.RenameKind, "Family", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (item.ElementId == null)
                    {
                        continue;
                    }

                    Element element = doc.GetElement(item.ElementId);
                    Family family = element as Family;
                    if (family == null)
                    {
                        continue;
                    }

                    string currentName = family.Name ?? string.Empty;
                    string expectedNewName = item.NewName ?? string.Empty;
                    if (!string.Equals(currentName, expectedNewName, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    family.Name = item.OldName ?? string.Empty;
                    result.RenamedFamiliesCount++;
                }

                transaction.Commit();
            }

            return result;
        }
    }
}
