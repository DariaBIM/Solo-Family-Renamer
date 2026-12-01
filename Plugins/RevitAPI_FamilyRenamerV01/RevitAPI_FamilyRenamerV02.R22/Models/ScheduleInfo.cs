using Autodesk.Revit.DB;

namespace RevitAPI_FamilyRenamerV02.R22.Models
{
    public class ScheduleInfo
    {
        public ElementId Id { get; set; }

        public string Name { get; set; }

        public ViewSchedule Schedule { get; set; }

        public override string ToString()
        {
            return Name ?? string.Empty;
        }
    }
}
