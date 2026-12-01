using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using RevitAPI_FamilyRenamerV02.R22.Models;

namespace RevitAPI_FamilyRenamerV02.R22.Services
{
    public class FamilyCollectorService
    {
        private readonly FamilyCountService _familyCountService;

        public FamilyCollectorService()
        {
            _familyCountService = new FamilyCountService();
        }

        public List<FamilyRenameRow> GetFamilyRows(Document doc)
        {
            Dictionary<ElementId, int> familyInstanceCounts = _familyCountService.GetFamilyInstanceCounts(doc);

            return new FilteredElementCollector(doc)
                .OfClass(typeof(Family))
                .Cast<Family>()
                .Where(family => family != null)
                .Select(family =>
                {
                    int countInModel;
                    if (!familyInstanceCounts.TryGetValue(family.Id, out countInModel))
                    {
                        countInModel = 0;
                    }

                    return new FamilyRenameRow
                    {
                        FamilyId = family.Id,
                        FamilyName = family.Name,
                        CategoryName = family.FamilyCategory != null ? family.FamilyCategory.Name : string.Empty,
                        CountInModel = countInModel,
                        FamilyReference = family
                    };
                })
                .OrderBy(row => row.CategoryName)
                .ThenBy(row => row.FamilyName)
                .ToList();
        }
    }
}
