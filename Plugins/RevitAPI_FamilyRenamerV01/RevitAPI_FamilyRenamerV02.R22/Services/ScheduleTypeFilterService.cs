using System.Collections.Generic;
using Autodesk.Revit.DB;

namespace RevitAPI_FamilyRenamerV02.R22.Services
{
    public class ScheduleTypeFilterService
    {
        public HashSet<ElementId> GetTypeIdsFromSchedule(Document doc, ViewSchedule schedule)
        {
            var typeIds = new HashSet<ElementId>();
            if (doc == null || schedule == null)
            {
                return typeIds;
            }

            try
            {
                foreach (Element element in new FilteredElementCollector(doc, schedule.Id))
                {
                    if (element == null)
                    {
                        continue;
                    }

                    FamilyInstance instance = element as FamilyInstance;
                    if (instance != null)
                    {
                        FamilySymbol symbol = instance.Symbol;
                        if (symbol != null)
                        {
                            typeIds.Add(symbol.Id);
                        }

                        continue;
                    }

                    FamilySymbol familySymbol = element as FamilySymbol;
                    if (familySymbol != null)
                    {
                        typeIds.Add(familySymbol.Id);
                        continue;
                    }

                    ElementType elementType = element as ElementType;
                    if (elementType != null)
                    {
                        typeIds.Add(elementType.Id);
                    }
                }
            }
            catch
            {
                return new HashSet<ElementId>();
            }

            return typeIds;
        }
    }
}
