using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Autodesk.Revit.DB;
using ClosedXML.Excel;
using RevitAPI_FamilyRenamerV02.R22.Models;
using RevitAPI_FamilyRenamerV02.R22.Services;
using ZimovetsPluginLibrary.Parameters.Export.Models;
using ZimovetsPluginLibrary.Parameters.Export.Services;
using ZimovetsPluginLibrary.Parameters.Import.Services;

namespace XlsxRoundTrip.Tests
{
    internal static class Program
    {
        private static int _failures;

        private static int Main()
        {
            AppDomain.CurrentDomain.AssemblyResolve += ResolveRevitApi;
            string directory = Path.Combine(Path.GetTempPath(), "FamilyRenamer-XlsxRoundTrip");
            Directory.CreateDirectory(directory);

            CheckFamiliesExport(Path.Combine(directory, "Families.xlsx"));
            CheckMappingExport(Path.Combine(directory, "Mapping.xlsx"));
            CheckFamiliesCsvHeaders(Path.Combine(directory, "Families-csv-headers.xlsx"));
            CheckMappingCsvHeaders(Path.Combine(directory, "Mapping-csv-headers.xlsx"));
            CheckMappingFamilyNameImport(directory);
            CheckFamilyImportProposals(directory);
            CheckExcelKeepsNamesAsText(directory);

            if (_failures == 0)
            {
                Console.WriteLine("XLSX round trip passed. Files: " + directory);
                return 0;
            }

            Console.WriteLine("XLSX round trip failed: " + _failures);
            return 1;
        }

        private static Assembly ResolveRevitApi(object sender, ResolveEventArgs args)
        {
            if (args.Name.StartsWith("RevitAPI,", StringComparison.Ordinal))
            {
                return Assembly.LoadFrom(@"C:\Program Files\Autodesk\Revit 2022\RevitAPI.dll");
            }

            return null;
        }

        private static void CheckFamiliesExport(string path)
        {
            var rows = new List<FamilyRenameRow>
            {
                Row("Doors", "Door-Single", "Door-Single"),
                Row("Windows", "Окно глухое", string.Empty),
                Row("Doors", "Door Single", "Door Single")
            };

            ExportFamilies(rows, path);
            SetByFamilyName(path, "Families", "Door-Single", "Дверь-А");
            SetByFamilyName(path, "Families", "Окно глухое", string.Empty);
            SetByFamilyName(path, "Families", "Door Single", "Door-Single A");

            List<CsvFamilyRenameItem> imported = ImportFamilies(path);
            Expect("families count", 3, imported.Count);
            ExpectItem(imported, "Door-Single", "Дверь-А");
            ExpectItem(imported, "Окно глухое", string.Empty);
            ExpectItem(imported, "Door Single", "Door-Single A");
        }

        private static void CheckMappingExport(string path)
        {
            var rows = new List<MappingRenameRow>
            {
                MapRow("Окна", "Окно", "Тип 1", string.Empty, string.Empty),
                MapRow("Окна", "Окно", "Тип 2", string.Empty, string.Empty),
                MapRow("Doors", "Door-Single", "Type A", string.Empty, string.Empty)
            };

            ExportMapping(rows, path);
            SetByFamilyAndType(path, "Mapping Table", "Окно", "Тип 1", string.Empty, "Створка");
            SetByFamilyAndType(path, "Mapping Table", "Окно", "Тип 2", "Окно-Новое", string.Empty);
            SetByFamilyAndType(path, "Mapping Table", "Door-Single", "Type A", "Door-Single A", "Type-B");

            List<MappingCsvItem> imported = ImportMapping(path);
            Expect("mapping count", 3, imported.Count);
            ExpectMap(imported, "Окно", "Тип 1", string.Empty, "Створка");
            ExpectMap(imported, "Окно", "Тип 2", "Окно-Новое", string.Empty);
            ExpectMap(imported, "Door-Single", "Type A", "Door-Single A", "Type-B");
        }

        private static void CheckFamiliesCsvHeaders(string path)
        {
            ExportTable table = new ExportTable();
            table.Columns.Add(new ExportColumn("FamilyId", "FamilyId"));
            table.Columns.Add(new ExportColumn("OldFamilyName", "OldFamilyName"));
            table.Columns.Add(new ExportColumn("NewFamilyName", "NewFamilyName"));
            table.Columns.Add(new ExportColumn("Category", "Category"));
            table.Columns.Add(new ExportColumn("CountInModel", "CountInModel"));
            table.Columns.Add(new ExportColumn("IsUsed", "IsUsed"));
            ExportRow exportRow = new ExportRow();
            exportRow.SetValue("FamilyId", "42");
            exportRow.SetValue("OldFamilyName", "Door-Single");
            exportRow.SetValue("NewFamilyName", string.Empty);
            exportRow.SetValue("Category", "Doors");
            exportRow.SetValue("CountInModel", "1");
            exportRow.SetValue("IsUsed", "Yes");
            table.Rows.Add(exportRow);
            new ExcelExportService().Export(table, path, SheetOptions("FamiliesCsv"));

            SetColumn(path, "FamiliesCsv", "OldFamilyName", "Door-Single", "NewFamilyName", "Дверь-А");
            CsvFamilyRenameItem item = ImportFamilies(path).Single();
            Expect("csv family id", 42L, item.FamilyId);
            Expect("csv old name", "Door-Single", item.OldFamilyName);
            Expect("csv new name", "Дверь-А", item.NewFamilyName);
        }

        private static void CheckMappingCsvHeaders(string path)
        {
            ExportTable table = new ExportTable();
            table.Columns.Add(new ExportColumn("Family", "Family"));
            table.Columns.Add(new ExportColumn("Type", "Type"));
            table.Columns.Add(new ExportColumn("NewFamilyName", "New Family Name"));
            table.Columns.Add(new ExportColumn("NewTypeName", "New Type Name"));
            ExportRow exportRow = new ExportRow();
            exportRow.SetValue("Family", "Окно");
            exportRow.SetValue("Type", "Тип 1");
            exportRow.SetValue("NewFamilyName", string.Empty);
            exportRow.SetValue("NewTypeName", string.Empty);
            table.Rows.Add(exportRow);
            new ExcelExportService().Export(table, path, SheetOptions("MappingCsv"));

            SetByFamilyAndType(path, "MappingCsv", "Окно", "Тип 1", "Окно-Новое", string.Empty);
            MappingCsvItem item = ImportMapping(path).Single();
            Expect("csv map family", "Окно", item.Family);
            Expect("csv map type", "Тип 1", item.Type);
            Expect("csv map new family", "Окно-Новое", item.NewFamilyName);
            Expect("csv map new type", string.Empty, item.NewTypeName);
        }

        private static void CheckMappingFamilyNameImport(string directory)
        {
            MappingRenameRow[] model = new[]
            {
                MappingRow(10, "Anchor Tag", "Boxed", false, string.Empty, string.Empty),
                MappingRow(10, "Anchor Tag", "Standard", true, string.Empty, "KeepStandard"),
                MappingRow(10, "Anchor Tag", "Concealed", false, "Previous", "Leave"),
                MappingRow(10, "Anchor Tag", "Wide", false, string.Empty, "WideType"),
                MappingRow(11, "Anchor Tag", "Boxed", true, "OtherFamily", "OtherType"),
                MappingRow(20, "Door", "Single", true, "DoorStay", "DoorType")
            };

            RunMappingCase(directory, "name-only", model, new[]
            {
                new[] { "Anchor Tag", "Boxed", "A1", "D1" }
            }, delegate(MappingRenameRow[] rows, MappingImportProposalResult result)
            {
                Expect("name-only message", "Imported 1 rows. Matched 1 mapping rows.", result.Message);
                ExpectFamily(rows, 10, "A1");
                ExpectType(rows, 10, "Boxed", "D1", true);
                ExpectType(rows, 10, "Standard", "KeepStandard", true);
                ExpectType(rows, 10, "Concealed", "Leave", false);
                ExpectType(rows, 10, "Wide", "WideType", false);
                ExpectRow(rows, 11, "Boxed", "OtherFamily", "OtherType", true);
                ExpectRow(rows, 20, "Single", "DoorStay", "DoorType", true);
            });

            RunMappingCase(directory, "different-names", model, new[]
            {
                new[] { "Anchor Tag", "Boxed", "A1", "D1" },
                new[] { "Anchor Tag", "Standard", "A2", "S1" },
                new[] { "Anchor Tag", "Wide", "A3", "W1" },
                new[] { "Anchor Tag", "Missing", "A3", "M1" },
                new[] { "Anchor Tag", "Concealed", "A1", "C1" }
            }, delegate(MappingRenameRow[] rows, MappingImportProposalResult result)
            {
                Expect("different message", "Imported 5 rows. Matched 4 mapping rows." + Environment.NewLine + "Family \"Anchor Tag\": kept \"A1\"; ignored \"A2\", \"A3\".", result.Message);
                ExpectFamily(rows, 10, "A1");
                ExpectType(rows, 10, "Boxed", "D1", true);
                ExpectType(rows, 10, "Standard", "S1", true);
                ExpectType(rows, 10, "Wide", "W1", true);
                ExpectType(rows, 10, "Concealed", "C1", true);
                ExpectRow(rows, 11, "Boxed", "OtherFamily", "OtherType", true);
            });

            RunMappingCase(directory, "leading-empty", model, new[]
            {
                new[] { "Anchor Tag", "Standard", "   ", "S1" },
                new[] { "Anchor Tag", "Boxed", "A1", "D1" }
            }, delegate(MappingRenameRow[] rows, MappingImportProposalResult result)
            {
                Expect("leading-empty message", "Imported 2 rows. Matched 2 mapping rows.", result.Message);
                ExpectFamily(rows, 10, "A1");
                ExpectType(rows, 10, "Standard", "S1", true);
                ExpectType(rows, 10, "Boxed", "D1", true);
                ExpectType(rows, 10, "Concealed", "Leave", false);
                ExpectType(rows, 10, "Wide", "WideType", false);
            });

            RunMappingCase(directory, "reverse-order", model, new[]
            {
                new[] { "Anchor Tag", "Standard", "A2", "S1" },
                new[] { "Anchor Tag", "Boxed", "A1", "D1" }
            }, delegate(MappingRenameRow[] rows, MappingImportProposalResult result)
            {
                Expect("reverse message", "Imported 2 rows. Matched 2 mapping rows." + Environment.NewLine + "Family \"Anchor Tag\": kept \"A2\"; ignored \"A1\".", result.Message);
                ExpectFamily(rows, 10, "A2");
                ExpectType(rows, 10, "Standard", "S1", true);
                ExpectType(rows, 10, "Boxed", "D1", true);
                ExpectType(rows, 10, "Concealed", "Leave", false);
                ExpectType(rows, 10, "Wide", "WideType", false);
            });

            MappingRenameRow[] existingNames = new[]
            {
                MappingRow(10, "Anchor Tag", "Boxed", false, "Existing", "OldType"),
                MappingRow(10, "Anchor Tag", "Standard", false, "ExistingToo", "StandardType")
            };
            RunMappingCase(directory, "no-family-name", existingNames, new[]
            {
                new[] { "Anchor Tag", "Boxed", " ", "D1" }
            }, delegate(MappingRenameRow[] rows, MappingImportProposalResult result)
            {
                Expect("blank message", "Imported 1 rows. Matched 1 mapping rows.", result.Message);
                ExpectRow(rows, 10, "Boxed", "Existing", "D1", true);
                ExpectRow(rows, 10, "Standard", "ExistingToo", "StandardType", false);
            });
        }

        private static void RunMappingCase(string directory, string name, MappingRenameRow[] model, string[][] fileRows, Action<MappingRenameRow[], MappingImportProposalResult> assert)
        {
            string folder = Path.Combine(directory, name);
            Directory.CreateDirectory(folder);
            RunImported(model, ImportMappingCsvFile(Path.Combine(folder, "mapping.csv"), fileRows), assert, name + " csv");
            RunImported(model, ImportMappingXlsx(Path.Combine(folder, "display.xlsx"), true, fileRows), assert, name + " xlsx");
            RunImported(model, ImportMappingXlsx(Path.Combine(folder, "legacy.xlsx"), false, fileRows), assert, name + " legacy xlsx");
        }

        private static void RunImported(MappingRenameRow[] model, List<MappingCsvItem> items, Action<MappingRenameRow[], MappingImportProposalResult> assert, string name)
        {
            MappingRenameRow[] rows = CloneRows(model);
            MappingImportProposalResult result = new MappingImportProposalService().Apply(rows, items);
            if (result == null)
            {
                Fail(name + " returned no result");
                return;
            }

            assert(rows, result);
        }

        private static List<MappingCsvItem> ImportMappingCsvFile(string path, string[][] fileRows)
        {
            var lines = new List<string>
            {
                "Count,Category,Family,Type,New Family Name,New Type Name"
            };
            foreach (string[] fileRow in fileRows)
            {
                lines.Add("1,Tags," + fileRow[0] + "," + fileRow[1] + "," + fileRow[2] + "," + fileRow[3]);
            }

            File.WriteAllLines(path, lines, new UTF8Encoding(true));
            return new MappingCsvImportService().ImportMappingCsv(path);
        }

        private static List<MappingCsvItem> ImportMappingXlsx(string path, bool displayHeaders, string[][] fileRows)
        {
            ExportTable table = new ExportTable();
            if (displayHeaders)
            {
                table.Columns.Add(new ExportColumn("Family", "Family Name"));
                table.Columns.Add(new ExportColumn("Type", "Type Name"));
                table.Columns.Add(new ExportColumn("NewFamilyName", "New Family Name"));
                table.Columns.Add(new ExportColumn("NewTypeName", "New Type Name"));
            }
            else
            {
                table.Columns.Add(new ExportColumn("Family", "Family"));
                table.Columns.Add(new ExportColumn("Type", "Type"));
                table.Columns.Add(new ExportColumn("NewFamilyName", "NewFamilyName"));
                table.Columns.Add(new ExportColumn("NewTypeName", "NewTypeName"));
            }

            foreach (string[] fileRow in fileRows)
            {
                ExportRow exportRow = new ExportRow();
                exportRow.SetValue("Family", fileRow[0]);
                exportRow.SetValue("Type", fileRow[1]);
                exportRow.SetValue("NewFamilyName", fileRow[2]);
                exportRow.SetValue("NewTypeName", fileRow[3]);
                table.Rows.Add(exportRow);
            }

            new ExcelExportService().Export(table, path, SheetOptions(displayHeaders ? "Mapping Table" : "MappingCsv"));
            return new ImportTableMapper().MapMappingImportTable(new ExcelImportService().Import(path));
        }

        private static MappingRenameRow[] CloneRows(MappingRenameRow[] model)
        {
            var clones = new MappingRenameRow[model.Length];
            for (int index = 0; index < model.Length; index++)
            {
                MappingRenameRow row = model[index];
                clones[index] = new MappingRenameRow
                {
                    FamilyId = row.FamilyId,
                    FamilyName = row.FamilyName,
                    TypeName = row.TypeName,
                    IsSelected = row.IsSelected,
                    NewFamilyName = row.NewFamilyName,
                    NewTypeName = row.NewTypeName
                };
            }

            return clones;
        }

        private static MappingRenameRow MappingRow(int familyId, string familyName, string typeName, bool selected, string newFamilyName, string newTypeName)
        {
            return new MappingRenameRow
            {
                FamilyId = new ElementId(familyId),
                FamilyName = familyName,
                TypeName = typeName,
                IsSelected = selected,
                NewFamilyName = newFamilyName,
                NewTypeName = newTypeName
            };
        }

        private static void ExpectFamily(MappingRenameRow[] rows, int familyId, string newFamilyName)
        {
            foreach (MappingRenameRow row in rows)
            {
                if (row.FamilyId == null || row.FamilyId.IntegerValue != familyId)
                {
                    continue;
                }

                Expect(row.FamilyName + " / " + row.TypeName + " family", newFamilyName, row.NewFamilyName);
            }
        }

        private static void ExpectType(MappingRenameRow[] rows, int familyId, string typeName, string newTypeName, bool selected)
        {
            ExpectRow(rows, familyId, typeName, null, newTypeName, selected);
        }

        private static void ExpectRow(MappingRenameRow[] rows, int familyId, string typeName, string newFamilyName, string newTypeName, bool selected)
        {
            MappingRenameRow row = rows.FirstOrDefault(candidate =>
                candidate.FamilyId != null
                && candidate.FamilyId.IntegerValue == familyId
                && string.Equals(candidate.TypeName, typeName, StringComparison.Ordinal));
            if (row == null)
            {
                Fail("model row was not found: " + familyId + " / " + typeName);
                return;
            }

            if (newFamilyName != null)
            {
                Expect(typeName + " family", newFamilyName, row.NewFamilyName);
            }

            Expect(typeName + " type", newTypeName, row.NewTypeName);
            if (row.IsSelected != selected)
            {
                Fail(typeName + " selected expected " + selected + " but was " + row.IsSelected);
            }
        }

        private static void CheckFamilyImportProposals(string directory)
        {
            FamilyRenameRow[] model = new[]
            {
                FamilyRow(10, "5/8", false, string.Empty),
                FamilyRow(11, "1/2", false, "Keep"),
                FamilyRow(12, "Door", true, "DoorStay")
            };

            RunFamilyCase(directory, "family-once", model, new[]
            {
                new[] { "10", "5/8", "A1" }
            }, delegate(FamilyRenameRow[] rows, FamilyImportProposalResult result)
            {
                Expect("family once", "Imported 1 rows. Matched 1 families.", result.Message);
                ExpectFamilyRow(rows, 10, "A1", true);
                ExpectFamilyRow(rows, 11, "Keep", false);
                ExpectFamilyRow(rows, 12, "DoorStay", true);
            });

            RunFamilyCase(directory, "family-different", model, new[]
            {
                new[] { "10", "5/8", "A1" },
                new[] { "10", "5/8", "A2" },
                new[] { "10", "5/8", "A3" }
            }, delegate(FamilyRenameRow[] rows, FamilyImportProposalResult result)
            {
                Expect("family different", "Imported 3 rows. Matched 3 families." + Environment.NewLine + "Family \"5/8\": kept \"A1\"; ignored \"A2\", \"A3\".", result.Message);
                ExpectFamilyRow(rows, 10, "A1", true);
                ExpectFamilyRow(rows, 11, "Keep", false);
            });

            RunFamilyCase(directory, "family-leading-empty", model, new[]
            {
                new[] { "12", "Door", "Z9" },
                new[] { "10", "5/8", "   " },
                new[] { "10", "5/8", "A1" }
            }, delegate(FamilyRenameRow[] rows, FamilyImportProposalResult result)
            {
                Expect("family leading", "Imported 3 rows. Matched 3 families.", result.Message);
                ExpectFamilyRow(rows, 10, "A1", true);
                ExpectFamilyRow(rows, 12, "Z9", true);
                ExpectFamilyRow(rows, 11, "Keep", false);
            });

            RunFamilyCase(directory, "family-reverse", model, new[]
            {
                new[] { "10", "5/8", "A2" },
                new[] { "10", "5/8", "A1" }
            }, delegate(FamilyRenameRow[] rows, FamilyImportProposalResult result)
            {
                Expect("family reverse", "Imported 2 rows. Matched 2 families." + Environment.NewLine + "Family \"5/8\": kept \"A2\"; ignored \"A1\".", result.Message);
                ExpectFamilyRow(rows, 10, "A2", true);
            });

            RunFamilyCase(directory, "family-blank", model, new[]
            {
                new[] { "11", "1/2", " " }
            }, delegate(FamilyRenameRow[] rows, FamilyImportProposalResult result)
            {
                Expect("family blank", "Imported 1 rows. Matched 1 families.", result.Message);
                ExpectFamilyRow(rows, 11, "Keep", true);
                ExpectFamilyRow(rows, 10, string.Empty, false);
            });
        }

        private static void CheckExcelKeepsNamesAsText(string directory)
        {
            string[] names = new[] { "5/8", "1/2", "01", "0" };
            string[] newNames = new[] { "1/2", "01", "0", "5/8" };
            var familyRows = new List<FamilyRenameRow>();
            for (int index = 0; index < names.Length; index++)
            {
                familyRows.Add(FamilyRow(30 + index, names[index], false, newNames[index]));
            }

            string familiesPath = Path.Combine(directory, "Families-text.xlsx");
            ExportFamilies(familyRows, familiesPath);
            for (int index = 0; index < names.Length; index++)
            {
                ExpectStoredText(familiesPath, "Families", "Family Name", names[index], "Family Name", names[index]);
                ExpectStoredText(familiesPath, "Families", "Family Name", names[index], "New Family Name", newNames[index]);
            }

            string familiesSaved = Path.Combine(directory, "Families-text-excel.xlsx");
            SaveWithExcel(familiesPath, familiesSaved);
            List<CsvFamilyRenameItem> familyItems = new ImportTableMapper().MapFamilyImportTable(new ExcelImportService().Import(familiesSaved));
            FamilyRenameRow[] familyModel = new[]
            {
                FamilyRow(30, "5/8", false, string.Empty),
                FamilyRow(31, "1/2", false, string.Empty),
                FamilyRow(32, "01", false, string.Empty),
                FamilyRow(33, "0", false, string.Empty),
                FamilyRow(34, "Other", false, "Stay")
            };
            FamilyImportProposalResult familyResult = new FamilyImportProposalService().Apply(familyModel, familyItems);
            Expect("families text message", "Imported 4 rows. Matched 4 families.", familyResult.Message);
            ExpectFamilyRow(familyModel, 30, "1/2", true);
            ExpectFamilyRow(familyModel, 31, "01", true);
            ExpectFamilyRow(familyModel, 32, "0", true);
            ExpectFamilyRow(familyModel, 33, "5/8", true);
            ExpectFamilyRow(familyModel, 34, "Stay", false);

            var mappingRows = new List<MappingRenameRow>
            {
                MappingRow(40, "5/8", "1/2", false, "01", "0"),
                MappingRow(40, "5/8", "01", false, string.Empty, "5/8"),
                MappingRow(40, "5/8", "0", true, "   ", "1/2"),
                MappingRow(40, "5/8", "Hidden", false, string.Empty, "Leave")
            };
            string mappingPath = Path.Combine(directory, "Mapping-text.xlsx");
            ExportMapping(mappingRows.GetRange(0, 3), mappingPath);
            ExpectStoredText(mappingPath, "Mapping Table", "Type Name", "1/2", "Family Name", "5/8");
            ExpectStoredText(mappingPath, "Mapping Table", "Type Name", "1/2", "New Family Name", "01");
            ExpectStoredText(mappingPath, "Mapping Table", "Type Name", "1/2", "New Type Name", "0");
            ExpectStoredText(mappingPath, "Mapping Table", "Type Name", "01", "New Type Name", "5/8");
            ExpectStoredText(mappingPath, "Mapping Table", "Type Name", "0", "New Type Name", "1/2");

            string mappingSaved = Path.Combine(directory, "Mapping-text-excel.xlsx");
            SaveWithExcel(mappingPath, mappingSaved);
            List<MappingCsvItem> mappingItems = new ImportTableMapper().MapMappingImportTable(new ExcelImportService().Import(mappingSaved));
            MappingRenameRow[] mappingModel = new[]
            {
                MappingRow(40, "5/8", "1/2", false, string.Empty, string.Empty),
                MappingRow(40, "5/8", "01", false, string.Empty, string.Empty),
                MappingRow(40, "5/8", "0", true, string.Empty, string.Empty),
                MappingRow(40, "5/8", "Hidden", false, string.Empty, "Leave")
            };
            MappingImportProposalResult mappingResult = new MappingImportProposalService().Apply(mappingModel, mappingItems);
            Expect("mapping text message", "Imported 3 rows. Matched 3 mapping rows.", mappingResult.Message);
            ExpectFamily(mappingModel, 40, "01");
            ExpectType(mappingModel, 40, "1/2", "0", true);
            ExpectType(mappingModel, 40, "01", "5/8", true);
            ExpectType(mappingModel, 40, "0", "1/2", true);
            ExpectType(mappingModel, 40, "Hidden", "Leave", false);
        }

        private static void RunFamilyCase(string directory, string name, FamilyRenameRow[] model, string[][] fileRows, Action<FamilyRenameRow[], FamilyImportProposalResult> assert)
        {
            string folder = Path.Combine(directory, name);
            Directory.CreateDirectory(folder);
            RunFamilyImported(model, ImportFamilyCsv(Path.Combine(folder, "families.csv"), fileRows), assert, name + " csv");
            RunFamilyImported(model, ImportFamilyXlsx(Path.Combine(folder, "legacy.xlsx"), false, fileRows), assert, name + " xlsx");
            RunFamilyImported(model, ImportFamilyXlsx(Path.Combine(folder, "display.xlsx"), true, fileRows), assert, name + " display xlsx");
        }

        private static void RunFamilyImported(FamilyRenameRow[] model, List<CsvFamilyRenameItem> items, Action<FamilyRenameRow[], FamilyImportProposalResult> assert, string name)
        {
            FamilyRenameRow[] rows = CloneFamilyRows(model);
            FamilyImportProposalResult result = new FamilyImportProposalService().Apply(rows, items);
            if (result == null)
            {
                Fail(name + " returned no result");
                return;
            }

            assert(rows, result);
        }

        private static List<CsvFamilyRenameItem> ImportFamilyCsv(string path, string[][] fileRows)
        {
            var lines = new List<string>
            {
                "FamilyId,OldFamilyName,NewFamilyName,Category,CountInModel,IsUsed"
            };
            foreach (string[] fileRow in fileRows)
            {
                lines.Add(fileRow[0] + "," + fileRow[1] + "," + fileRow[2] + ",Doors,1,Yes");
            }

            File.WriteAllLines(path, lines, new UTF8Encoding(true));
            return new RevitAPI_FamilyRenamerV02.R22.Services.CsvImportService().ImportFamilyRenameCsv(path);
        }

        private static List<CsvFamilyRenameItem> ImportFamilyXlsx(string path, bool displayHeaders, string[][] fileRows)
        {
            ExportTable table = new ExportTable();
            if (displayHeaders)
            {
                table.Columns.Add(new ExportColumn("OldFamilyName", "Family Name"));
                table.Columns.Add(new ExportColumn("NewFamilyName", "New Family Name"));
            }
            else
            {
                table.Columns.Add(new ExportColumn("FamilyId", "FamilyId"));
                table.Columns.Add(new ExportColumn("OldFamilyName", "OldFamilyName"));
                table.Columns.Add(new ExportColumn("NewFamilyName", "NewFamilyName"));
            }

            foreach (string[] fileRow in fileRows)
            {
                ExportRow exportRow = new ExportRow();
                if (!displayHeaders)
                {
                    exportRow.SetValue("FamilyId", fileRow[0]);
                }

                exportRow.SetValue("OldFamilyName", fileRow[1]);
                exportRow.SetValue("NewFamilyName", fileRow[2]);
                table.Rows.Add(exportRow);
            }

            ExcelExportOptions options = SheetOptions(displayHeaders ? "Families" : "FamiliesCsv");
            options.TextColumnKeys.Add("OldFamilyName");

            new ExcelExportService().Export(table, path, options);
            return new ImportTableMapper().MapFamilyImportTable(new ExcelImportService().Import(path));
        }

        private static void ExpectStoredText(string path, string sheetName, string keyHeader, string keyValue, string valueHeader, string expected)
        {
            using (XLWorkbook workbook = new XLWorkbook(path))
            {
                IXLWorksheet sheet = workbook.Worksheet(sheetName);
                int keyColumn = FindHeader(sheet, keyHeader);
                int valueColumn = FindHeader(sheet, valueHeader);
                int lastRow = sheet.LastRowUsed().RowNumber();
                for (int rowNumber = 2; rowNumber <= lastRow; rowNumber++)
                {
                    if (!string.Equals(sheet.Cell(rowNumber, keyColumn).GetString(), keyValue, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    IXLCell cell = sheet.Cell(rowNumber, valueColumn);
                    if (cell.DataType != XLDataType.Text)
                    {
                        Fail(valueHeader + " for " + keyValue + " was stored as " + cell.DataType);
                    }

                    Expect(valueHeader + " " + keyValue, expected, cell.GetString());
                    return;
                }
            }

            Fail("stored text row was not found: " + keyValue);
        }

        private static void SaveWithExcel(string sourcePath, string destinationPath)
        {
            if (File.Exists(destinationPath))
            {
                File.Delete(destinationPath);
            }

            Type excelType = Type.GetTypeFromProgID("Excel.Application");
            if (excelType == null)
            {
                Fail("Excel is not available");
                return;
            }

            object excel = null;
            object workbook = null;
            try
            {
                excel = Activator.CreateInstance(excelType);
                dynamic application = excel;
                application.Visible = false;
                application.DisplayAlerts = false;
                workbook = application.Workbooks.Open(sourcePath);
                dynamic book = workbook;
                book.SaveAs(destinationPath, 51);
                book.Close(false);
                workbook = null;
                application.Quit();
            }
            catch (Exception ex)
            {
                Fail("Excel save failed: " + ex.GetType().Name + " " + ex.Message);
            }
            finally
            {
                try
                {
                    if (workbook != null)
                    {
                        ((dynamic)workbook).Close(false);
                    }

                    if (excel != null)
                    {
                        ((dynamic)excel).Quit();
                    }
                }
                catch (Exception)
                {
                }
            }
        }

        private static FamilyRenameRow[] CloneFamilyRows(FamilyRenameRow[] model)
        {
            var clones = new FamilyRenameRow[model.Length];
            for (int index = 0; index < model.Length; index++)
            {
                FamilyRenameRow row = model[index];
                clones[index] = FamilyRow(row.FamilyId.IntegerValue, row.FamilyName, row.IsSelected, row.NewFamilyName);
            }

            return clones;
        }

        private static FamilyRenameRow FamilyRow(int familyId, string familyName, bool selected, string newFamilyName)
        {
            return new FamilyRenameRow
            {
                FamilyId = new ElementId(familyId),
                FamilyName = familyName,
                IsSelected = selected,
                NewFamilyName = newFamilyName
            };
        }

        private static void ExpectFamilyRow(FamilyRenameRow[] rows, int familyId, string newFamilyName, bool selected)
        {
            FamilyRenameRow row = rows.FirstOrDefault(candidate =>
                candidate.FamilyId != null && candidate.FamilyId.IntegerValue == familyId);
            if (row == null)
            {
                Fail("family was not found: " + familyId);
                return;
            }

            Expect("family " + familyId, newFamilyName, row.NewFamilyName);
            if (row.IsSelected != selected)
            {
                Fail("family " + familyId + " selected expected " + selected + " but was " + row.IsSelected);
            }
        }

        private static FamilyRenameRow Row(string category, string familyName, string newFamilyName)
        {
            return new FamilyRenameRow
            {
                CategoryName = category,
                FamilyName = familyName,
                NewFamilyName = newFamilyName,
                CountInModel = 2,
                IsSelected = true
            };
        }

        private static MappingRenameRow MapRow(string category, string familyName, string typeName, string newFamilyName, string newTypeName)
        {
            return new MappingRenameRow
            {
                CategoryName = category,
                FamilyName = familyName,
                TypeName = typeName,
                NewFamilyName = newFamilyName,
                NewTypeName = newTypeName,
                CountInModel = 1,
                IsSelected = true
            };
        }

        private static void ExportFamilies(IList<FamilyRenameRow> rows, string path)
        {
            ExportTable table = new FamilyExcelExportTableBuilder().BuildCurrentFamiliesTable(rows, "RoundTrip");
            new ExcelExportService().Export(table, path, SheetOptions("Families"));
        }

        private static void ExportMapping(IList<MappingRenameRow> rows, string path)
        {
            ExportTable table = new MappingExcelExportTableBuilder().BuildCurrentMappingTable(rows, "RoundTrip");
            new ExcelExportService().Export(table, path, SheetOptions("Mapping Table"));
        }

        private static ExcelExportOptions SheetOptions(string sheetName)
        {
            return new ExcelExportOptions
            {
                SheetName = sheetName,
                UseAutoFilter = true,
                FreezeTopRow = true,
                AdjustColumnsToContents = true,
                StyleHeader = true,
                TextColumnKeys = new List<string>
                {
                    "FamilyName",
                    "NewFamilyName",
                    "TypeName",
                    "NewTypeName"
                }
            };
        }

        private static List<CsvFamilyRenameItem> ImportFamilies(string path)
        {
            return new ImportTableMapper().MapFamilyImportTable(new ExcelImportService().Import(path));
        }

        private static List<MappingCsvItem> ImportMapping(string path)
        {
            return new ImportTableMapper().MapMappingImportTable(new ExcelImportService().Import(path));
        }

        private static void SetByFamilyName(string path, string sheetName, string familyName, string newFamilyName)
        {
            SetColumn(path, sheetName, "Family Name", familyName, "New Family Name", newFamilyName);
        }

        private static void SetByFamilyAndType(string path, string sheetName, string familyName, string typeName, string newFamilyName, string newTypeName)
        {
            using (XLWorkbook workbook = new XLWorkbook(path))
            {
                IXLWorksheet sheet = workbook.Worksheet(sheetName);
                int familyColumn = FindHeader(sheet, "Family Name", "Family");
                int typeColumn = FindHeader(sheet, "Type Name", "Type");

                int newFamilyColumn = FindHeader(sheet, "New Family Name");
                int newTypeColumn = FindHeader(sheet, "New Type Name");
                int lastRow = sheet.LastRowUsed().RowNumber();
                bool found = false;
                for (int rowNumber = 2; rowNumber <= lastRow; rowNumber++)
                {
                    if (!string.Equals(sheet.Cell(rowNumber, familyColumn).GetString(), familyName, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (!string.Equals(sheet.Cell(rowNumber, typeColumn).GetString(), typeName, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    sheet.Cell(rowNumber, newFamilyColumn).Value = newFamilyName;
                    sheet.Cell(rowNumber, newTypeColumn).Value = newTypeName;
                    found = true;
                }

                if (!found)
                {
                    Fail("row not found: " + familyName + " / " + typeName);
                }

                workbook.Save();
            }
        }

        private static void SetColumn(string path, string sheetName, string keyHeader, string keyValue, string valueHeader, string newValue)
        {
            using (XLWorkbook workbook = new XLWorkbook(path))
            {
                IXLWorksheet sheet = workbook.Worksheet(sheetName);
                int keyColumn = FindHeader(sheet, keyHeader);
                int valueColumn = FindHeader(sheet, valueHeader);
                int lastRow = sheet.LastRowUsed().RowNumber();
                bool found = false;
                for (int rowNumber = 2; rowNumber <= lastRow; rowNumber++)
                {
                    if (!string.Equals(sheet.Cell(rowNumber, keyColumn).GetString(), keyValue, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    sheet.Cell(rowNumber, valueColumn).Value = newValue;
                    found = true;
                }

                if (!found)
                {
                    Fail("row not found: " + keyValue);
                }

                workbook.Save();
            }
        }

        private static int FindHeader(IXLWorksheet sheet, params string[] headers)
        {
            int lastColumn = sheet.LastColumnUsed().ColumnNumber();
            foreach (string header in headers)
            {
                for (int columnNumber = 1; columnNumber <= lastColumn; columnNumber++)
                {
                    if (string.Equals(sheet.Cell(1, columnNumber).GetString().Trim(), header, StringComparison.OrdinalIgnoreCase))
                    {
                        return columnNumber;
                    }
                }
            }

            Fail("header not found: " + string.Join(" or ", headers));
            return 0;
        }

        private static void ExpectItem(List<CsvFamilyRenameItem> items, string oldName, string newName)
        {
            CsvFamilyRenameItem item = items.FirstOrDefault(candidate =>
                string.Equals(candidate.OldFamilyName, oldName, StringComparison.Ordinal));
            if (item == null)
            {
                Fail("family was not matched: " + oldName);
                return;
            }

            Expect(oldName, newName, item.NewFamilyName);
        }

        private static void ExpectMap(List<MappingCsvItem> items, string familyName, string typeName, string newFamilyName, string newTypeName)
        {
            MappingCsvItem item = items.FirstOrDefault(candidate =>
                string.Equals(candidate.Family, familyName, StringComparison.Ordinal)
                && string.Equals(candidate.Type, typeName, StringComparison.Ordinal));
            if (item == null)
            {
                Fail("mapping row was not matched: " + familyName + " / " + typeName);
                return;
            }

            Expect(familyName + " family", newFamilyName, item.NewFamilyName);
            Expect(typeName + " type", newTypeName, item.NewTypeName);
        }

        private static void Expect(string name, string expected, string actual)
        {
            if (!string.Equals(expected, actual, StringComparison.Ordinal))
            {
                Fail(name + " expected '" + expected + "' but was '" + actual + "'");
            }
        }

        private static void Expect(string name, long expected, long actual)
        {
            if (expected != actual)
            {
                Fail(name + " expected " + expected + " but was " + actual);
            }
        }

        private static void Expect(string name, int expected, int actual)
        {
            if (expected != actual)
            {
                Fail(name + " expected " + expected + " but was " + actual);
            }
        }

        private static void Fail(string message)
        {
            Console.WriteLine("FAIL: " + message);
            _failures++;
        }
    }
}
