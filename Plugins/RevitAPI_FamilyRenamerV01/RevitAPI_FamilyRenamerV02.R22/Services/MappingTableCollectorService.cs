using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using RevitAPI_FamilyRenamerV02.R22.Models;

namespace RevitAPI_FamilyRenamerV02.R22.Services
{
    public class MappingTableCollectorService
    {
        public List<MappingRenameRow> GetMappingRows(Document doc)
        {
            Dictionary<ElementId, int> typeInstanceCounts = GetTypeInstanceCounts(doc);
            var rows = new List<MappingRenameRow>();

            foreach (FamilySymbol symbol in new FilteredElementCollector(doc)
                .OfClass(typeof(FamilySymbol))
                .Cast<FamilySymbol>())
            {
                if (symbol == null)
                {
                    continue;
                }

                Family family = symbol.Family;
                if (family == null)
                {
                    continue;
                }

                int countInModel;
                if (!typeInstanceCounts.TryGetValue(symbol.Id, out countInModel))
                {
                    countInModel = 0;
                }

                string categoryName = family.FamilyCategory != null
                    ? family.FamilyCategory.Name
                    : string.Empty;

                rows.Add(new MappingRenameRow
                {
                    IsSelected = true,
                    FamilyId = family.Id,
                    TypeId = symbol.Id,
                    CountInModel = countInModel,
                    CategoryName = categoryName,
                    FamilyName = family.Name ?? string.Empty,
                    TypeName = symbol.Name ?? string.Empty,
                    NewFamilyName = string.Empty,
                    NewTypeName = string.Empty,
                    Status = string.Empty,
                    FamilyReference = family,
                    TypeReference = symbol
                });
            }

            return rows
                .OrderBy(row => row.CategoryName)
                .ThenBy(row => row.FamilyName)
                .ThenBy(row => row.TypeName)
                .ToList();
        }

        private Dictionary<ElementId, int> GetTypeInstanceCounts(Document doc)
        {
            var counts = new Dictionary<ElementId, int>();

            foreach (FamilyInstance instance in new FilteredElementCollector(doc)
                .OfClass(typeof(FamilyInstance))
                .WhereElementIsNotElementType()
                .Cast<FamilyInstance>())
            {
                if (instance == null)
                {
                    continue;
                }

                FamilySymbol symbol = instance.Symbol;
                if (symbol == null)
                {
                    continue;
                }

                ElementId typeId = symbol.Id;
                int currentCount;
                if (counts.TryGetValue(typeId, out currentCount))
                {
                    counts[typeId] = currentCount + 1;
                }
                else
                {
                    counts[typeId] = 1;
                }
            }

            return counts;
        }
    }
}
