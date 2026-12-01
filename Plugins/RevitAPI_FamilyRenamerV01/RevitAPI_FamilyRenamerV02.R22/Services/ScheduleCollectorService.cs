using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using RevitAPI_FamilyRenamerV02.R22.Models;

namespace RevitAPI_FamilyRenamerV02.R22.Services
{
    public class ScheduleCollectorService
    {
        public List<ScheduleInfo> GetSchedules(Document doc)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(ViewSchedule))
                .Cast<ViewSchedule>()
                .Where(IsUsableSchedule)
                .OrderBy(schedule => schedule.Name)
                .Select(schedule => new ScheduleInfo
                {
                    Id = schedule.Id,
                    Name = schedule.Name,
                    Schedule = schedule
                })
                .ToList();
        }

        private static bool IsUsableSchedule(ViewSchedule schedule)
        {
            if (schedule == null)
            {
                return false;
            }

            if (schedule.IsTemplate)
            {
                return false;
            }

            if (schedule.IsTitleblockRevisionSchedule)
            {
                return false;
            }

            return true;
        }
    }
}
