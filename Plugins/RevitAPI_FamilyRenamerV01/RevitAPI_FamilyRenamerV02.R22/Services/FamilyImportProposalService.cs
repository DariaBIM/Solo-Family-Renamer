using System;
using System.Collections.Generic;
using System.Text;
using Autodesk.Revit.DB;
using RevitAPI_FamilyRenamerV02.R22.Models;

namespace RevitAPI_FamilyRenamerV02.R22.Services
{
    public class FamilyImportProposalResult
    {
        public string Message { get; set; }
    }

    public class FamilyImportProposalService
    {
        public FamilyImportProposalResult Apply(IEnumerable<FamilyRenameRow> rows, IList<CsvFamilyRenameItem> importedItems)
        {
            var modelRows = new List<FamilyRenameRow>();
            if (rows != null)
            {
                foreach (FamilyRenameRow row in rows)
                {
                    if (row != null)
                    {
                        modelRows.Add(row);
                    }
                }
            }

            if (importedItems == null)
            {
                importedItems = new List<CsvFamilyRenameItem>();
            }

            var choices = new List<FamilyChoice>();
            int matchedCount = 0;

            foreach (CsvFamilyRenameItem item in importedItems)
            {
                if (item == null)
                {
                    continue;
                }

                FamilyRenameRow row = FindRow(modelRows, item);
                if (row == null)
                {
                    continue;
                }

                matchedCount++;
                row.IsSelected = true;

                FamilyChoice choice = FindChoice(choices, row);
                if (choice == null)
                {
                    choice = new FamilyChoice
                    {
                        FamilyId = ReadFamilyId(row.FamilyId),
                        FamilyName = row.FamilyName ?? string.Empty
                    };
                    choices.Add(choice);
                }

                string proposedName = item.NewFamilyName == null ? string.Empty : item.NewFamilyName.Trim();
                if (proposedName.Length == 0)
                {
                    continue;
                }

                if (choice.ChosenName == null)
                {
                    choice.ChosenName = proposedName;
                }
                else if (!string.Equals(choice.ChosenName, proposedName, StringComparison.Ordinal)
                    && !choice.IgnoredNames.Contains(proposedName))
                {
                    choice.IgnoredNames.Add(proposedName);
                }
            }

            foreach (FamilyChoice choice in choices)
            {
                if (string.IsNullOrEmpty(choice.ChosenName))
                {
                    continue;
                }

                foreach (FamilyRenameRow row in modelRows)
                {
                    if (BelongsToChoice(row, choice))
                    {
                        row.NewFamilyName = choice.ChosenName;
                    }
                }
            }

            return new FamilyImportProposalResult
            {
                Message = BuildMessage(importedItems.Count, matchedCount, choices)
            };
        }

        private static FamilyRenameRow FindRow(List<FamilyRenameRow> modelRows, CsvFamilyRenameItem item)
        {
            if (item.FamilyId > 0)
            {
                foreach (FamilyRenameRow candidate in modelRows)
                {
                    if (ReadFamilyId(candidate.FamilyId) == item.FamilyId)
                    {
                        return candidate;
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(item.OldFamilyName))
            {
                return null;
            }

            foreach (FamilyRenameRow candidate in modelRows)
            {
                if (string.Equals(candidate.FamilyName, item.OldFamilyName, StringComparison.OrdinalIgnoreCase))
                {
                    return candidate;
                }
            }

            return null;
        }

        private static FamilyChoice FindChoice(List<FamilyChoice> choices, FamilyRenameRow row)
        {
            long familyId = ReadFamilyId(row.FamilyId);
            foreach (FamilyChoice choice in choices)
            {
                if (familyId > 0)
                {
                    if (choice.FamilyId == familyId)
                    {
                        return choice;
                    }
                }
                else if (choice.FamilyId <= 0
                    && string.Equals(choice.FamilyName, row.FamilyName, StringComparison.OrdinalIgnoreCase))
                {
                    return choice;
                }
            }

            return null;
        }

        private static bool BelongsToChoice(FamilyRenameRow row, FamilyChoice choice)
        {
            long rowId = ReadFamilyId(row.FamilyId);
            if (choice.FamilyId > 0)
            {
                return rowId == choice.FamilyId;
            }

            return string.Equals(row.FamilyName, choice.FamilyName, StringComparison.OrdinalIgnoreCase);
        }

        private static long ReadFamilyId(ElementId familyId)
        {
            if (familyId == null)
            {
                return 0;
            }

#if REVIT2024_OR_GREATER
            return familyId.Value;
#else
            return familyId.IntegerValue;
#endif
        }

        private static string BuildMessage(int importedCount, int matchedCount, List<FamilyChoice> choices)
        {
            var builder = new StringBuilder();
            builder.AppendFormat("Imported {0} rows. Matched {1} families.", importedCount, matchedCount);
            foreach (FamilyChoice choice in choices)
            {
                if (choice.IgnoredNames.Count == 0)
                {
                    continue;
                }

                builder.AppendLine();
                builder.Append("Family \"");
                builder.Append(choice.FamilyName);
                builder.Append("\": kept \"");
                builder.Append(choice.ChosenName);
                builder.Append("\"; ignored \"");
                builder.Append(string.Join("\", \"", choice.IgnoredNames.ToArray()));
                builder.Append("\".");
            }

            return builder.ToString();
        }

        private sealed class FamilyChoice
        {
            public long FamilyId;
            public string FamilyName;
            public string ChosenName;
            public List<string> IgnoredNames = new List<string>();
        }
    }
}
