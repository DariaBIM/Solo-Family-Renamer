namespace RevitAPI_FamilyRenamerV02.R22.Models
{
    public class CsvFamilyRenameItem
    {
        public long FamilyId { get; set; }

        public string OldFamilyName { get; set; }

        public string NewFamilyName { get; set; }

        public string Category { get; set; }

        public int CountInModel { get; set; }

        public string IsUsed { get; set; }
    }
}
