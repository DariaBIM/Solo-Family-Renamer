# Build the portfolio snapshot

This copy preserves the original project files and visible Post-build events. It has not been compiled in the publishing environment.

## Requirements

Use Windows with Visual Studio/MSBuild capable of the target framework, the .NET Framework 4.8.1 targeting pack for Revit 2022–2024, .NET 8 for 2025–2026 and .NET 10 for 2027. The plugin folder's `global.json` requests SDK 10.0.100. Full IDE support for .NET 10 requires an appropriately updated Visual Studio; an older IDE may report unsupported-target diagnostics.

Supply `RevitAPI.dll` and `RevitAPIUI.dll` from your licensed matching Revit installation. They are not redistributed here.

## Restore packages

From the repository root, with the NuGet CLI available:

```powershell
nuget install Library\ZimovetsPluginLibrary.Parameters.Export\packages.config -OutputDirectory Library\ZimovetsPluginLibrary.Parameters.Export\packages -NonInteractive
```

The original library projects use explicit references to that package directory, including ClosedXML 0.95.4, DocumentFormat.OpenXml 2.7.2, ExcelNumberFormat 1.0.10, System.IO.Packaging 4.0.0 and PDFsharp 1.50.5147. Preserve the package versions and directory layout expected by the project files.

## Configure Revit references

Open `Plugins\RevitAPI_FamilyRenamerV01\RevitAPI_FamilyRenamerV01.sln`.

Check the `HintPath` values for the two Revit API assemblies in each project you intend to build. Most reference `C:\Program Files\Autodesk\Revit <year>`. The copied 2025 project retains the author's custom `Revit_API_References\Revit 2025` location: change the references in your own checkout to your installation/reference folder. The historical path is not a dependency to download.

For Revit 2022, build the classic .NET Framework project using Visual Studio/MSBuild, rather than assuming `dotnet build` can build it.

## Build without deploying

The original Post-build events copy files into the current user's installed Solo plugin folders and write `.addin` registrations. They also remove precisely named legacy Family Renamer registrations. **Use a non-deploying build first when reviewing this portfolio**, particularly if you already have Solo installed.

From the repository root in a Visual Studio Developer PowerShell:

```powershell
msbuild Plugins\RevitAPI_FamilyRenamerV01\RevitAPI_FamilyRenamerV02.R22\RevitAPI_FamilyRenamerV02.R22.csproj /p:Configuration=Release /p:Platform=x64 /p:PostBuildEvent=
```

Choose the corresponding project for another Revit year. Review all build diagnostics; this document is a build procedure, not a claim of a successful build on the reader's computer.

## Local deployment

Only use the preserved Post-build events when you intend to deploy this source copy. In Visual Studio, inspect **Project Properties → Build Events** for the classic project, or **Build → Events** for SDK-style projects.

| Component | Per-user path |
| --- | --- |
| Plugin DLL and dependencies | `%LocalAppData%\Solo\Plugins\FamilyRenamer\<year>\` |
| Add-in manifest | `%AppData%\Autodesk\Revit\Addins\<year>\Solo.FamilyRenamer.addin` |

Close Revit before deployment; restart it afterwards. The command is available through Add-Ins / External Tools without the separate Solo Ribbon source. Do not register a second manifest pointing to the same command alongside an already installed copy.

The entry point is `RevitAPI_FamilyRenamerV02.R22.Main`; the DLL filename is `Solo.FamilyRenamer.dll`. Open a Revit project before running the command.

## Existing verification harness

`XlsxRoundTrip.Tests` contains the existing spreadsheet/import proposal verification program. It is included for code review; it was not executed in this publishing environment. It references the Revit 2022 API and restored spreadsheet dependencies.
