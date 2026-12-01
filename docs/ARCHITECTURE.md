# Architecture and code review guide

## Data flow

```mermaid
flowchart TD
    A[Revit command: Main] --> B[WPF view and view model]
    B --> C[Collectors and proposal rows]
    C --> D[Text tools or CSV/XLSX exchange]
    D --> E[Validation services]
    E --> F[Apply through Revit transactions]
    F --> G[Result and rename history]
```

## Responsibilities

| Location | Responsibility |
| --- | --- |
| `Main.cs` | Revit command entry point and dialog creation |
| `MainView/`, `Views/` | XAML interfaces and view event handling, including cell editing/clipboard behavior |
| `ViewModels/` | Observable state, commands, selections and workflow orchestration |
| `Models/` | Family/type proposal rows, selection modes and rename history |
| `Services/` | Collectors, validation, rename/undo operations, import mapping and document extraction |
| `Utils/` | Command implementation and text case conversion |
| `Library/*Export` and `Library/*Import` | Reusable tables and file format services |
| `Resources/` | Icons, WPF styles and embedded documentation |

The UI follows an MVVM structure and also contains substantial view code for grid interactions. The source is preserved as an example of the actual project rather than rewritten as a minimal teaching sample.

## Decisions to inspect

- Proposed names are represented separately from original Revit names.
- Families and Mapping share text tools but target different naming levels.
- Validation and model mutation live in separate services.
- Renaming uses Revit transactions and explicitly selected proposals.
- Year-specific projects link the same source files while selecting the appropriate runtime/API references.
- CSV/XLSX workflows map imported table values into proposals before model changes.
- About extracts embedded documents and opens them with the user's default applications.

## Boundaries

The Google Sheets export service in the shared library is an unimplemented stub; the Family Renamer UI uses local CSV/XLSX workflows. Source Schedule controls are hidden in the current release. This snapshot does not include the separate ribbon product or installer source.
