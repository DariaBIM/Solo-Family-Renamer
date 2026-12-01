using Autodesk.Revit.DB;

namespace RevitAPI_FamilyRenamerV02.R22.Models
{
    public class MappingRenameHistoryItem
    {
        public ElementId ElementId { get; set; }

        public string OldName { get; set; }

        public string NewName { get; set; }

        public string RenameKind { get; set; }
    }
}
