using System;
using System.Collections.Generic;
using System.Linq;
using RevitAPI_FamilyRenamerV02.R22.Models;

namespace RevitAPI_FamilyRenamerV02.R22.Services
{
    public class MappingRenameValidationService
    {
        private static readonly char[] InvalidCharacters =
        {
            '\\', '/', ':', ';', '?', '*', '<', '>', '|', '"', '[', ']', '{', '}'
        };

        public void Validate(IList<MappingRenameRow> rows)
        {
            if (rows == null)
            {
                return;
            }

            var pendingRows = new List<MappingRenameRow>();

            foreach (MappingRenameRow row in rows)
            {
                if (!row.IsSelected)
                {
                    row.Status = "Not selected";
                    continue;
                }

                string trimmedNewFamilyName = GetTrimmed(row.NewFamilyName);
                string trimmedNewTypeName = GetTrimmed(row.NewTypeName);

                if (string.IsNullOrEmpty(trimmedNewFamilyName) && string.IsNullOrEmpty(trimmedNewTypeName))
                {
                    row.Status = "Empty new names";
                    continue;
                }

                string trimmedFamilyName = GetTrimmed(row.FamilyName);
                string trimmedTypeName = GetTrimmed(row.TypeName);

                bool familyUnchanged = string.IsNullOrEmpty(trimmedNewFamilyName)
                    || string.Equals(trimmedNewFamilyName, trimmedFamilyName, StringComparison.OrdinalIgnoreCase);
                bool typeUnchanged = string.IsNullOrEmpty(trimmedNewTypeName)
                    || string.Equals(trimmedNewTypeName, trimmedTypeName, StringComparison.OrdinalIgnoreCase);

                if (familyUnchanged && typeUnchanged)
                {
                    row.Status = "No change";
                    continue;
                }

                if ((!string.IsNullOrEmpty(trimmedNewFamilyName) && HasInvalidCharacters(trimmedNewFamilyName))
                    || (!string.IsNullOrEmpty(trimmedNewTypeName) && HasInvalidCharacters(trimmedNewTypeName)))
                {
                    row.Status = "Invalid characters";
                    continue;
                }

                row.Status = string.Empty;
                pendingRows.Add(row);
            }

            ApplyFamilyRenameConflicts(rows);
            RemoveResolvedRows(pendingRows, "Family rename conflict");

            ApplyTypeNameConflicts(rows, pendingRows);
            RemoveResolvedRows(pendingRows, "Type name conflict");

            ApplyDuplicateTypeMapping(pendingRows);
            RemoveResolvedRows(pendingRows, "Duplicate type mapping");

            foreach (MappingRenameRow row in pendingRows)
            {
                row.Status = "OK";
            }
        }

        private static void ApplyFamilyRenameConflicts(IList<MappingRenameRow> rows)
        {
            IEnumerable<IGrouping<string, MappingRenameRow>> familyGroups = rows
                .Where(row => row.IsSelected)
                .GroupBy(row => GetTrimmed(row.FamilyName), StringComparer.OrdinalIgnoreCase);

            foreach (IGrouping<string, MappingRenameRow> familyGroup in familyGroups)
            {
                var distinctNewFamilyNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (MappingRenameRow row in familyGroup)
                {
                    string trimmedNewFamilyName = GetTrimmed(row.NewFamilyName);
                    if (!string.IsNullOrEmpty(trimmedNewFamilyName))
                    {
                        distinctNewFamilyNames.Add(trimmedNewFamilyName);
                    }
                }

                if (distinctNewFamilyNames.Count <= 1)
                {
                    continue;
                }

                foreach (MappingRenameRow row in familyGroup)
                {
                    row.Status = "Family rename conflict";
                }
            }
        }

        private static void ApplyTypeNameConflicts(IList<MappingRenameRow> allRows, List<MappingRenameRow> pendingRows)
        {
            foreach (MappingRenameRow row in pendingRows.ToList())
            {
                string trimmedNewTypeName = GetTrimmed(row.NewTypeName);
                if (string.IsNullOrEmpty(trimmedNewTypeName))
                {
                    continue;
                }

                string trimmedFamilyName = GetTrimmed(row.FamilyName);
                bool hasConflict = allRows.Any(otherRow =>
                {
                    if (ReferenceEquals(otherRow, row))
                    {
                        return false;
                    }

                    if (!string.Equals(GetTrimmed(otherRow.FamilyName), trimmedFamilyName, StringComparison.OrdinalIgnoreCase))
                    {
                        return false;
                    }

                    return string.Equals(GetTrimmed(otherRow.TypeName), trimmedNewTypeName, StringComparison.OrdinalIgnoreCase);
                });

                if (hasConflict)
                {
                    row.Status = "Type name conflict";
                }
            }
        }

        private static void ApplyDuplicateTypeMapping(List<MappingRenameRow> pendingRows)
        {
            IEnumerable<IGrouping<string, MappingRenameRow>> familyGroups = pendingRows
                .Where(row => string.IsNullOrEmpty(row.Status))
                .GroupBy(row => GetTrimmed(row.FamilyName), StringComparer.OrdinalIgnoreCase);

            foreach (IGrouping<string, MappingRenameRow> familyGroup in familyGroups)
            {
                var finalTypeNameCounts = new Dictionary<string, List<MappingRenameRow>>(StringComparer.OrdinalIgnoreCase);

                foreach (MappingRenameRow row in familyGroup)
                {
                    string finalTypeName = GetFinalTypeName(row);
                    List<MappingRenameRow> rowsWithFinalTypeName;
                    if (!finalTypeNameCounts.TryGetValue(finalTypeName, out rowsWithFinalTypeName))
                    {
                        rowsWithFinalTypeName = new List<MappingRenameRow>();
                        finalTypeNameCounts[finalTypeName] = rowsWithFinalTypeName;
                    }

                    rowsWithFinalTypeName.Add(row);
                }

                foreach (KeyValuePair<string, List<MappingRenameRow>> pair in finalTypeNameCounts)
                {
                    if (pair.Value.Count <= 1)
                    {
                        continue;
                    }

                    foreach (MappingRenameRow row in pair.Value)
                    {
                        row.Status = "Duplicate type mapping";
                    }
                }
            }
        }

        private static string GetFinalTypeName(MappingRenameRow row)
        {
            string trimmedNewTypeName = GetTrimmed(row.NewTypeName);
            if (!string.IsNullOrEmpty(trimmedNewTypeName))
            {
                return trimmedNewTypeName;
            }

            return GetTrimmed(row.TypeName);
        }

        private static void RemoveResolvedRows(List<MappingRenameRow> pendingRows, string status)
        {
            pendingRows.RemoveAll(row => string.Equals(row.Status, status, StringComparison.Ordinal));
        }

        private static string GetTrimmed(string value)
        {
            return value == null ? string.Empty : value.Trim();
        }

        private static bool HasInvalidCharacters(string value)
        {
            return value.IndexOfAny(InvalidCharacters) >= 0;
        }
    }
}
