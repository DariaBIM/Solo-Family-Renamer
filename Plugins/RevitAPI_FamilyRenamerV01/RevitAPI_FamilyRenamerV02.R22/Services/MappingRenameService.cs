using System;
using System.Collections.Generic;
using Autodesk.Revit.DB;
using RevitAPI_FamilyRenamerV02.R22.Models;

namespace RevitAPI_FamilyRenamerV02.R22.Services
{
    public class MappingRenameService
    {
        public MappingRenameResult Apply(Document doc, IList<MappingRenameRow> rows)
        {
            var result = new MappingRenameResult();
            if (rows == null || rows.Count == 0)
            {
                return result;
            }

            using (Transaction transaction = new Transaction(doc, "Apply Mapping Rename"))
            {
                transaction.Start();

                var familiesToRename = new Dictionary<Family, string>();
                foreach (MappingRenameRow row in rows)
                {
                    if (!row.IsSelected || row.Status != "OK" || row.FamilyReference == null)
                    {
                        continue;
                    }

                    string trimmedNewFamilyName = GetTrimmed(row.NewFamilyName);
                    if (string.IsNullOrEmpty(trimmedNewFamilyName))
                    {
                        continue;
                    }

                    string currentFamilyName = row.FamilyReference.Name ?? string.Empty;
                    if (string.Equals(trimmedNewFamilyName, currentFamilyName, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    familiesToRename[row.FamilyReference] = trimmedNewFamilyName;
                }

                foreach (KeyValuePair<Family, string> familyRename in familiesToRename)
                {
                    if (familyRename.Key == null)
                    {
                        continue;
                    }

                    familyRename.Key.Name = familyRename.Value;
                    result.RenamedFamiliesCount++;
                }

                foreach (MappingRenameRow row in rows)
                {
                    if (!row.IsSelected || row.Status != "OK" || row.TypeReference == null)
                    {
                        continue;
                    }

                    string trimmedNewTypeName = GetTrimmed(row.NewTypeName);
                    if (string.IsNullOrEmpty(trimmedNewTypeName))
                    {
                        continue;
                    }

                    string currentTypeName = row.TypeReference.Name ?? string.Empty;
                    if (string.Equals(trimmedNewTypeName, currentTypeName, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    row.TypeReference.Name = trimmedNewTypeName;
                    result.RenamedTypesCount++;
                }

                transaction.Commit();
            }

            return result;
        }

        private static string GetTrimmed(string value)
        {
            return value == null ? string.Empty : value.Trim();
        }
    }
}
