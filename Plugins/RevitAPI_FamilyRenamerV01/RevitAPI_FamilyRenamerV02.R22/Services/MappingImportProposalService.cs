using System;
using System.Collections.Generic;
using System.Text;
using Autodesk.Revit.DB;
using RevitAPI_FamilyRenamerV02.R22.Models;

namespace RevitAPI_FamilyRenamerV02.R22.Services
{
    public class MappingImportProposalResult
    {
        public string Message { get; set; }
    }

    public class MappingImportProposalService
    {
        public MappingImportProposalResult Apply(IEnumerable<MappingRenameRow> rows, IList<MappingCsvItem> importedItems)
        {
            var modelRows = new List<MappingRenameRow>();
            if (rows != null)
            {
                foreach (MappingRenameRow row in rows)
                {
                    if (row != null)
                    {
                        modelRows.Add(row);
                    }
                }
            }

            if (importedItems == null)
            {
                importedItems = new List<MappingCsvItem>();
            }

            var choices = new List<FamilyChoice>();
            var matches = new List<MatchedType>();
            int matchedCount = 0;

            foreach (MappingCsvItem item in importedItems)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.Family) || string.IsNullOrWhiteSpace(item.Type))
                {
                    continue;
                }

                MappingRenameRow row = FindRow(modelRows, item);
                if (row == null)
                {
                    continue;
                }

                matchedCount++;
                matches.Add(new MatchedType
                {
                    Row = row,
                    Item = item
                });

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

                foreach (MappingRenameRow row in modelRows)
                {
                    if (BelongsToChoice(row, choice))
                    {
                        row.NewFamilyName = choice.ChosenName;
                    }
                }
            }

            foreach (MatchedType match in matches)
            {
                match.Row.NewTypeName = match.Item.NewTypeName ?? string.Empty;
                match.Row.IsSelected = true;
            }

            return new MappingImportProposalResult
            {
                Message = BuildMessage(importedItems.Count, matchedCount, choices)
            };
        }

        private static MappingRenameRow FindRow(List<MappingRenameRow> modelRows, MappingCsvItem item)
        {
            foreach (MappingRenameRow candidate in modelRows)
            {
                if (string.Equals(candidate.FamilyName, item.Family, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(candidate.TypeName, item.Type, StringComparison.OrdinalIgnoreCase))
                {
                    return candidate;
                }
            }

            return null;
        }

        private static FamilyChoice FindChoice(List<FamilyChoice> choices, MappingRenameRow row)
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

        private static bool BelongsToChoice(MappingRenameRow row, FamilyChoice choice)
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
            builder.AppendFormat("Imported {0} rows. Matched {1} mapping rows.", importedCount, matchedCount);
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

        private sealed class MatchedType
        {
            public MappingRenameRow Row;
            public MappingCsvItem Item;
        }
    }
}
