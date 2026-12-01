using Autodesk.Revit.DB;

namespace RevitAPI_FamilyRenamerV02.R22.Models
{
    public class RenameHistoryItem
    {
        public ElementId FamilyId { get; set; }

        public string OldFamilyName { get; set; }

        public string NewFamilyName { get; set; }
    }
}
