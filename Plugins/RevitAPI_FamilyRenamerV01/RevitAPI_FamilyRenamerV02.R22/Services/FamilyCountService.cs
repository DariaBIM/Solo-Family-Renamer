using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;

namespace RevitAPI_FamilyRenamerV02.R22.Services
{
    public class FamilyCountService
    {
        public Dictionary<ElementId, int> GetFamilyInstanceCounts(Document doc)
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

                Family family = symbol.Family;
                if (family == null)
                {
                    continue;
                }

                ElementId familyId = family.Id;
                int currentCount;
                if (counts.TryGetValue(familyId, out currentCount))
                {
                    counts[familyId] = currentCount + 1;
                }
                else
                {
                    counts[familyId] = 1;
                }
            }

            return counts;
        }
    }
}
