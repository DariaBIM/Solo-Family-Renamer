<img src="docs/media/Solo_FamilyRenamer.png" alt="Solo Family Renamer icon" width="100" />

# Solo · Family Renamer

**A Revit add-in for preparing, checking and applying family and type names in batches.**

Built by **Daria Zimovets** for BIM naming workflows using **C#, Autodesk Revit API, WPF and MVVM**.

[Product page](https://solo.d-s-zimovets.chatgpt.site/family-renamer/) · [User guide](https://curse-speedwell-ad3.notion.site/RevitAPI_FamilyRenamerV02-2024-38036a83621180f783d1f504f3c85ea5) · [Build instructions](docs/BUILD.md) · [Architecture](docs/ARCHITECTURE.md)

## The problem

Revit naming cleanup often means changing many related family and type names, checking conventions and exchanging proposed names with colleagues in spreadsheets. Editing each item individually makes the process repetitive and difficult to review as a whole.

Family Renamer brings existing names and proposed replacements into a table. Users prepare changes first, inspect validation feedback and then explicitly apply the batch to the active Revit document.

**Prepare names → Check → Apply**

## Interface

### Mapping: families and types together

![Mapping interface: filters, naming tools and editable proposals](docs/media/Mapping-overview.png)

### Families

![Families interface](docs/media/families-overview.png)

### Prepare names with text tools

![Uppercase proposals for selected Mapping rows](docs/media/Mapping-UPPER-selected-rows.png)

### Built-in documentation

![About window with offline Privacy Policy and PDF User Guide](docs/media/Family-Renamer-About.png)

## Video demonstrations

| Demo | Watch |
| --- | --- |
| Mapping filters and rename tools | [Play / download MP4](docs/media/Solo-Family-Renamer-Mapping-Updated-Silent.mp4) |
| XLSX export, spreadsheet editing and import | [Play / download MP4](docs/media/Solo-Family-Renamer-XLSX-Guide.mp4) |

The videos and screenshots are copied from the product's Notion user guide. Video playback depends on the GitHub viewer; the MP4 files can also be downloaded. The product page presents the online tutorials.

## Features

- **Families and Mapping tabs:** prepare family names alone or family and type names together.
- **Filters:** category, family-name search and used/unused scope.
- **Text tools:** uppercase, lowercase, title case, find/replace, prefix and suffix.
- **Editable proposals:** double-click editing, clipboard operations and row selection.
- **CSV/XLSX exchange:** export naming tables, prepare proposals externally and import them back.
- **Validation before Apply:** inspect names and conflicting proposals before changing the model.
- **Rename history:** dedicated services for reverting applied family/type renames.
- **Offline documents:** embedded privacy policy and PDF guide accessible through About.

## What this project demonstrates

| Area | Implementation |
| --- | --- |
| Revit API | Document collectors, family/type data and transaction-based renaming |
| WPF / MVVM | XAML views, bindings, commands and view-model state |
| Naming logic | Separate validation, text transformation and rename services |
| Spreadsheet workflows | Shared tabular import/export models and CSV/XLSX services |
| Multiple Revit releases | Six year-specific projects referencing shared sources |
| Documentation | Product guide, screenshots, videos and embedded help resources |

## Read the code

- [Main.cs](Plugins/RevitAPI_FamilyRenamerV01/RevitAPI_FamilyRenamerV02.R22/Main.cs) — Revit command entry point.
- [MainView.xaml](Plugins/RevitAPI_FamilyRenamerV01/RevitAPI_FamilyRenamerV02.R22/MainView/MainView.xaml) — main WPF interface.
- [MainViewViewModel.cs](Plugins/RevitAPI_FamilyRenamerV01/RevitAPI_FamilyRenamerV02.R22/ViewModels/MainViewViewModel.cs) — UI state and command coordination.
- [FamilyRenameValidationService.cs](Plugins/RevitAPI_FamilyRenamerV01/RevitAPI_FamilyRenamerV02.R22/Services/FamilyRenameValidationService.cs) — family-name validation.
- [MappingRenameValidationService.cs](Plugins/RevitAPI_FamilyRenamerV01/RevitAPI_FamilyRenamerV02.R22/Services/MappingRenameValidationService.cs) — family/type proposal validation.
- [FamilyRenameService.cs](Plugins/RevitAPI_FamilyRenamerV01/RevitAPI_FamilyRenamerV02.R22/Services/FamilyRenameService.cs) — transaction-based family renaming.
- [MappingRenameService.cs](Plugins/RevitAPI_FamilyRenamerV01/RevitAPI_FamilyRenamerV02.R22/Services/MappingRenameService.cs) — family/type rename execution.
- [XlsxRoundTrip.Tests](Plugins/RevitAPI_FamilyRenamerV01/XlsxRoundTrip.Tests) — existing import/export verification harness.

## Repository scope

This is an independent **portfolio source snapshot of version 1.0.0**, with a fresh repository history. It contains the Family Renamer source, its two import/export libraries, icons, embedded documents, and demonstration media. The original development repository and installed plugin are separate.

Existing class names, method names, namespaces, project names and source behavior are preserved, including the `Main` entry point. Historical `V01`, `V02` and `R22` identifiers in source/project names do not indicate the public product version.

The compiled assembly name in all six Revit projects is **`Solo.FamilyRenamer.dll`**. The add-in manifest is **`Solo.FamilyRenamer.addin`**.

| Revit | Target framework |
| --- | --- |
| 2022–2024 | .NET Framework 4.8.1 |
| 2025–2026 | .NET 8 for Windows |
| 2027 | .NET 10 for Windows |

Windows, the matching Revit API references and the documented build tools are needed to compile. Autodesk assemblies, NuGet package binaries, build outputs, installers and submission archives are not included. The shared Solo Ribbon is not part of this source snapshot; the standalone command is registered through its `.addin` manifest.

## Verification and current limitations

The portfolio copy has been checked for complete source/resource/project references and matching copied file hashes. It has **not** been compiled or run in Revit in this publishing environment. Build success and full in-Revit behavior are different checks.

An active Revit project must be open before launching the command. The Source Schedule UI is hidden in this release. Undo services are included, but the current documentation identifies the Undo workflow as not independently verified. See [build notes](docs/BUILD.md) for local reference paths and post-build deployment behavior.

## Author and usage

**Daria Zimovets** — BIM specialist developing Revit automation tools.

[GitHub](https://github.com/DariaBIM) · [Solo](https://solo.d-s-zimovets.chatgpt.site/) · [Support](mailto:zimovetslabs@gmail.com)

Published for portfolio review. No additional open-source license is granted by this publication; see [RIGHTS.md](RIGHTS.md).
