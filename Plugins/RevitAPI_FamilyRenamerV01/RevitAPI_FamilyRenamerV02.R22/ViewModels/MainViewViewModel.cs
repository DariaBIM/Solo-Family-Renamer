using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using Microsoft.Win32;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitAPI_FamilyRenamerV02.R22.Models;
using RevitAPI_FamilyRenamerV02.R22.Services;
using RevitAPI_FamilyRenamerV02.R22.Utils;
using ZimovetsPluginLibrary.Parameters.Export.Models;

namespace RevitAPI_FamilyRenamerV02.R22.ViewModels
{
    public class MainViewViewModel : INotifyPropertyChanged
    {
        public const string ScopeAllFamilies = "All Families";
        public const string ScopeUsedInModel = "Used in Model";
        public const string ScopeUnusedInModel = "Unused in Model";
        public const string AllCategories = "All Categories";

        private const int MappingTabIndex = 1;

        private readonly Document _document;
        private readonly ScheduleCollectorService _scheduleCollectorService;
        private readonly ScheduleTypeFilterService _scheduleTypeFilterService;
        private readonly FamilyCollectorService _familyCollectorService;
        private readonly MappingTableCollectorService _mappingTableCollectorService;
        private readonly FamilyRenameValidationService _familyRenameValidationService;
        private readonly FamilyRenameService _familyRenameService;
        private readonly MappingCsvImportService _mappingCsvImportService;
        private readonly MappingRenameValidationService _mappingRenameValidationService;
        private readonly MappingRenameService _mappingRenameService;
        private readonly MappingUndoRenameService _mappingUndoRenameService;
        private readonly CsvImportService _csvImportService;
        private readonly UndoRenameService _undoRenameService;
        private readonly MappingExcelExportTableBuilder _mappingExcelExportTableBuilder;
        private readonly FamilyExcelExportTableBuilder _familyExcelExportTableBuilder;
        private readonly FamilyCsvTemplateExportTableBuilder _familyCsvTemplateExportTableBuilder;
        private readonly MappingCsvTemplateExportTableBuilder _mappingCsvTemplateExportTableBuilder;
        private readonly ExportOrchestrator _exportOrchestrator;
        private readonly ZimovetsPluginLibrary.Parameters.Import.Services.ExcelImportService _excelImportService;
        private readonly ImportTableMapper _importTableMapper;
        private List<RenameHistoryItem> _lastRenameHistory;
        private List<MappingRenameHistoryItem> _lastMappingRenameHistory;
        private ScheduleInfo _selectedSchedule;
        private HashSet<ElementId> _scheduleTypeIds;
        private string _scopeFilter = ScopeAllFamilies;
        private string _selectedCategory = AllCategories;
        private string _searchText = string.Empty;
        private string _prefixText = string.Empty;
        private string _suffixText = string.Empty;
        private string _findText = string.Empty;
        private string _replaceText = string.Empty;
        private bool _fillOnlyEmptyNewNames = false;
        private ToolRowMode _selectedToolRowMode = ToolRowMode.Selected;
        private int _totalCount;
        private int _visibleCount;
        private int _selectedCount;
        private int _readyCount;
        private int _errorCount;
        private int _mappingTotalCount;
        private int _mappingVisibleCount;
        private int _mappingSelectedCount;
        private int _mappingReadyCount;
        private int _mappingErrorCount;
        private int _mappingFamiliesToRenameCount;
        private int _mappingTypesToRenameCount;
        private int _mappingErrorRowsCount;
        private int _selectedTabIndex;
        private MappingTargetMode _selectedMappingTarget = MappingTargetMode.Both;
        private bool? _isAllVisibleMappingSelected = false;
        private bool _isBulkUpdatingMappingSelection;
        private bool? _isAllVisibleFamiliesSelected = false;
        private bool _isBulkUpdatingFamilySelection;
        private ExportFormat _familiesExportFormat = ExportFormat.Csv;
        private ExportFormat _mappingExportFormat = ExportFormat.Csv;
        private ImportFormat _familiesImportFormat = ImportFormat.Csv;
        private ImportFormat _mappingImportFormat = ImportFormat.Csv;

        public string HostRevitVersion
        {
            get
            {
                if (_document == null || _document.Application == null)
                {
                    return string.Empty;
                }

                return _document.Application.VersionNumber ?? string.Empty;
            }
        }

        public MainViewViewModel(UIDocument uiDocument, Document document)
        {
            if (document == null)
            {
                throw new ArgumentNullException(nameof(document));
            }

            _document = document;
            _scheduleCollectorService = new ScheduleCollectorService();
            _scheduleTypeFilterService = new ScheduleTypeFilterService();
            _familyCollectorService = new FamilyCollectorService();
            _mappingTableCollectorService = new MappingTableCollectorService();
            _familyRenameValidationService = new FamilyRenameValidationService();
            _familyRenameService = new FamilyRenameService();
            _mappingCsvImportService = new MappingCsvImportService();
            _mappingRenameValidationService = new MappingRenameValidationService();
            _mappingRenameService = new MappingRenameService();
            _mappingUndoRenameService = new MappingUndoRenameService();
            _csvImportService = new CsvImportService();
            _undoRenameService = new UndoRenameService();
            _mappingExcelExportTableBuilder = new MappingExcelExportTableBuilder();
            _familyExcelExportTableBuilder = new FamilyExcelExportTableBuilder();
            _familyCsvTemplateExportTableBuilder = new FamilyCsvTemplateExportTableBuilder();
            _mappingCsvTemplateExportTableBuilder = new MappingCsvTemplateExportTableBuilder();
            _exportOrchestrator = new ExportOrchestrator();
            _excelImportService = new ZimovetsPluginLibrary.Parameters.Import.Services.ExcelImportService();
            _importTableMapper = new ImportTableMapper();
            Schedules = new ObservableCollection<ScheduleInfo>();
            Families = new ObservableCollection<FamilyRenameRow>();
            FamiliesView = CollectionViewSource.GetDefaultView(Families);
            FamiliesView.Filter = FilterFamilyRow;
            MappingRows = new ObservableCollection<MappingRenameRow>();
            MappingRowsView = CollectionViewSource.GetDefaultView(MappingRows);
            MappingRowsView.Filter = FilterMappingRow;
            ScopeFilterOptions = new ObservableCollection<string>
            {
                ScopeAllFamilies,
                ScopeUsedInModel,
                ScopeUnusedInModel
            };
            CategoryOptions = new ObservableCollection<string>();

            ImportFamiliesCommand = new RelayCommand(_ => ExecuteFamiliesImport());
            SetFamiliesImportCsvCommand = new RelayCommand(_ => SetFamiliesImportFormat(ImportFormat.Csv));
            SetFamiliesImportXlsxCommand = new RelayCommand(_ => SetFamiliesImportFormat(ImportFormat.Xlsx));
            ExportFamiliesCommand = new RelayCommand(_ => ExecuteFamiliesExport());
            SetFamiliesExportCsvCommand = new RelayCommand(_ => SetFamiliesExportFormat(ExportFormat.Csv));
            SetFamiliesExportXlsxCommand = new RelayCommand(_ => SetFamiliesExportFormat(ExportFormat.Xlsx));
            ImportMappingCommand = new RelayCommand(_ => ExecuteMappingImport());
            SetMappingImportCsvCommand = new RelayCommand(_ => SetMappingImportFormat(ImportFormat.Csv));
            SetMappingImportXlsxCommand = new RelayCommand(_ => SetMappingImportFormat(ImportFormat.Xlsx));
            ExportMappingCommand = new RelayCommand(_ => ExecuteMappingExport());
            SetMappingExportCsvCommand = new RelayCommand(_ => SetMappingExportFormat(ExportFormat.Csv));
            SetMappingExportXlsxCommand = new RelayCommand(_ => SetMappingExportFormat(ExportFormat.Xlsx));
            ValidateMappingCommand = new RelayCommand(_ => ValidateMappingRows());
            ApplyMappingRenameCommand = new RelayCommand(_ => ApplyMappingRename());
            UndoMappingRenameCommand = new RelayCommand(_ => UndoMappingRename());
            RefreshCommand = new RelayCommand(_ => Refresh());
            ValidateCommand = new RelayCommand(_ => ValidateRows());
            SelectAllVisibleCommand = new RelayCommand(_ => SelectAllVisible());
            ClearSelectionVisibleCommand = new RelayCommand(_ => ClearSelectionVisible());
            InvertSelectionVisibleCommand = new RelayCommand(_ => InvertSelectionVisible());
            ToggleAllVisibleFamilySelectionCommand = new RelayCommand(_ => ToggleAllVisibleFamilySelection());
            ToggleAllVisibleMappingSelectionCommand = new RelayCommand(_ => ToggleAllVisibleMappingSelection());
            SelectAllVisibleMappingCommand = new RelayCommand(_ => SelectAllVisibleMapping());
            ClearSelectionVisibleMappingCommand = new RelayCommand(_ => ClearSelectionVisibleMapping());
            InvertSelectionVisibleMappingCommand = new RelayCommand(_ => InvertSelectionVisibleMapping());
            UndoCommand = new RelayCommand(_ => UndoLastRename());
            ApplyRenameCommand = new RelayCommand(_ => ApplyRename());
            ApplyPrefixCommand = new RelayCommand(_ => ApplyPrefix());
            ApplySuffixCommand = new RelayCommand(_ => ApplySuffix());
            ApplyFindReplaceCommand = new RelayCommand(_ => ApplyFindReplace());
            ApplyUppercaseCommand = new RelayCommand(_ => ApplyUppercase());
            ApplyLowercaseCommand = new RelayCommand(_ => ApplyLowercase());
            ApplyTitleCaseCommand = new RelayCommand(_ => ApplyTitleCase());
            ClearNewNamesCommand = new RelayCommand(_ => ClearNewNames());
            CloseCommand = new RelayCommand(_ => OnClose());

            LoadSchedules();
            LoadFamilies();
            LoadMappingRows();
        }

        public ObservableCollection<ScheduleInfo> Schedules { get; }

        public ObservableCollection<FamilyRenameRow> Families { get; }

        public ICollectionView FamiliesView { get; }

        public ObservableCollection<MappingRenameRow> MappingRows { get; }

        public ICollectionView MappingRowsView { get; }

        public ScheduleInfo SelectedSchedule
        {
            get { return _selectedSchedule; }
            set
            {
                if (_selectedSchedule != value)
                {
                    _selectedSchedule = value;
                    OnPropertyChanged();
                    RebuildScheduleTypeFilter();
                    MappingRowsView.Refresh();
                    UpdateMappingCounters();
                }
            }
        }

        public ObservableCollection<string> ScopeFilterOptions { get; }

        public string ScopeFilter
        {
            get { return _scopeFilter; }
            set
            {
                if (_scopeFilter != value)
                {
                    _scopeFilter = value;
                    OnPropertyChanged();
                    RefreshFamilyViewAndCounters();
                }
            }
        }

        public ObservableCollection<string> CategoryOptions { get; }

        public string SelectedCategory
        {
            get { return _selectedCategory; }
            set
            {
                if (_selectedCategory != value)
                {
                    _selectedCategory = value;
                    OnPropertyChanged();
                    RefreshFamilyViewAndCounters();
                }
            }
        }

        public string SearchText
        {
            get { return _searchText; }
            set
            {
                if (_searchText != value)
                {
                    _searchText = value;
                    OnPropertyChanged();
                    RefreshFamilyViewAndCounters();
                }
            }
        }

        public string PrefixText
        {
            get { return _prefixText; }
            set { SetStringProperty(ref _prefixText, value); }
        }

        public string SuffixText
        {
            get { return _suffixText; }
            set { SetStringProperty(ref _suffixText, value); }
        }

        public string FindText
        {
            get { return _findText; }
            set { SetStringProperty(ref _findText, value); }
        }

        public string ReplaceText
        {
            get { return _replaceText; }
            set { SetStringProperty(ref _replaceText, value); }
        }

        public ToolRowMode SelectedToolRowMode
        {
            get { return _selectedToolRowMode; }
            set
            {
                if (_selectedToolRowMode != value)
                {
                    _selectedToolRowMode = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsToolRowModeSelected));
                    OnPropertyChanged(nameof(IsToolRowModeAll));
                }
            }
        }

        public bool IsToolRowModeSelected
        {
            get { return SelectedToolRowMode == ToolRowMode.Selected; }
            set
            {
                if (value)
                {
                    SelectedToolRowMode = ToolRowMode.Selected;
                }
            }
        }

        public bool IsToolRowModeAll
        {
            get { return SelectedToolRowMode == ToolRowMode.All; }
            set
            {
                if (value)
                {
                    SelectedToolRowMode = ToolRowMode.All;
                }
            }
        }

        public bool FillOnlyEmptyNewNames
        {
            get { return _fillOnlyEmptyNewNames; }
            set { SetBoolProperty(ref _fillOnlyEmptyNewNames, value); }
        }

        public int SelectedTabIndex
        {
            get { return _selectedTabIndex; }
            set
            {
                if (_selectedTabIndex != value)
                {
                    _selectedTabIndex = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsMappingTabSelected));
                }
            }
        }

        public bool IsMappingTabSelected
        {
            get { return SelectedTabIndex == MappingTabIndex; }
        }

        // Return IsMappingTabSelected here to show Source Schedule again.
        public bool IsSourceScheduleVisible
        {
            get { return false; }
        }

        public MappingTargetMode SelectedMappingTarget
        {
            get { return _selectedMappingTarget; }
            set
            {
                if (_selectedMappingTarget != value)
                {
                    _selectedMappingTarget = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsMappingTargetFamily));
                    OnPropertyChanged(nameof(IsMappingTargetType));
                    OnPropertyChanged(nameof(IsMappingTargetBoth));
                }
            }
        }

        public bool IsMappingTargetFamily
        {
            get { return SelectedMappingTarget == MappingTargetMode.Family; }
            set
            {
                if (value)
                {
                    SelectedMappingTarget = MappingTargetMode.Family;
                }
            }
        }

        public bool IsMappingTargetType
        {
            get { return SelectedMappingTarget == MappingTargetMode.Type; }
            set
            {
                if (value)
                {
                    SelectedMappingTarget = MappingTargetMode.Type;
                }
            }
        }

        public bool IsMappingTargetBoth
        {
            get { return SelectedMappingTarget == MappingTargetMode.Both; }
            set
            {
                if (value)
                {
                    SelectedMappingTarget = MappingTargetMode.Both;
                }
            }
        }

        public int TotalCount
        {
            get { return _totalCount; }
            private set { SetProperty(ref _totalCount, value); }
        }

        public int VisibleCount
        {
            get { return _visibleCount; }
            private set { SetProperty(ref _visibleCount, value); }
        }

        public int SelectedCount
        {
            get { return _selectedCount; }
            private set { SetProperty(ref _selectedCount, value); }
        }

        public int ReadyCount
        {
            get { return _readyCount; }
            private set { SetProperty(ref _readyCount, value); }
        }

        public int ErrorCount
        {
            get { return _errorCount; }
            private set { SetProperty(ref _errorCount, value); }
        }

        public int MappingTotalCount
        {
            get { return _mappingTotalCount; }
            private set { SetProperty(ref _mappingTotalCount, value); }
        }

        public int MappingVisibleCount
        {
            get { return _mappingVisibleCount; }
            private set { SetProperty(ref _mappingVisibleCount, value); }
        }

        public int MappingSelectedCount
        {
            get { return _mappingSelectedCount; }
            private set { SetProperty(ref _mappingSelectedCount, value); }
        }

        public int MappingReadyCount
        {
            get { return _mappingReadyCount; }
            private set { SetProperty(ref _mappingReadyCount, value); }
        }

        public int MappingErrorCount
        {
            get { return _mappingErrorCount; }
            private set { SetProperty(ref _mappingErrorCount, value); }
        }

        public int MappingFamiliesToRenameCount
        {
            get { return _mappingFamiliesToRenameCount; }
            private set { SetProperty(ref _mappingFamiliesToRenameCount, value); }
        }

        public int MappingTypesToRenameCount
        {
            get { return _mappingTypesToRenameCount; }
            private set { SetProperty(ref _mappingTypesToRenameCount, value); }
        }

        public int MappingErrorRowsCount
        {
            get { return _mappingErrorRowsCount; }
            private set { SetProperty(ref _mappingErrorRowsCount, value); }
        }

        public bool? IsAllVisibleMappingSelected
        {
            get { return _isAllVisibleMappingSelected; }
        }

        public bool? IsAllVisibleFamiliesSelected
        {
            get { return _isAllVisibleFamiliesSelected; }
        }

        public string CountersText
        {
            get
            {
                return string.Format(
                    "Visible: {0} | Total: {1} | Selected: {2} | Ready: {3} | Errors: {4}",
                    VisibleCount,
                    TotalCount,
                    SelectedCount,
                    ReadyCount,
                    ErrorCount);
            }
        }

        public ICommand ImportFamiliesCommand { get; }

        public ICommand SetFamiliesImportCsvCommand { get; }

        public ICommand SetFamiliesImportXlsxCommand { get; }

        public ImportFormat FamiliesImportFormat
        {
            get { return _familiesImportFormat; }
        }

        public string FamiliesImportModeLabel
        {
            get { return GetImportModeLabel(_familiesImportFormat); }
        }

        public ICommand ExportFamiliesCommand { get; }

        public ICommand SetFamiliesExportCsvCommand { get; }

        public ICommand SetFamiliesExportXlsxCommand { get; }

        public ExportFormat FamiliesExportFormat
        {
            get { return _familiesExportFormat; }
        }

        public string FamiliesExportModeLabel
        {
            get { return GetExportModeLabel(_familiesExportFormat); }
        }

        public ICommand ImportMappingCommand { get; }

        public ICommand SetMappingImportCsvCommand { get; }

        public ICommand SetMappingImportXlsxCommand { get; }

        public ImportFormat MappingImportFormat
        {
            get { return _mappingImportFormat; }
        }

        public string MappingImportModeLabel
        {
            get { return GetImportModeLabel(_mappingImportFormat); }
        }

        public ICommand ExportMappingCommand { get; }

        public ICommand SetMappingExportCsvCommand { get; }

        public ICommand SetMappingExportXlsxCommand { get; }

        public ExportFormat MappingExportFormat
        {
            get { return _mappingExportFormat; }
        }

        public string MappingExportModeLabel
        {
            get { return GetExportModeLabel(_mappingExportFormat); }
        }

        public ICommand ValidateMappingCommand { get; }

        public ICommand ApplyMappingRenameCommand { get; }

        public ICommand UndoMappingRenameCommand { get; }

        public ICommand RefreshCommand { get; }

        public ICommand ValidateCommand { get; }

        public ICommand SelectAllVisibleCommand { get; }

        public ICommand ClearSelectionVisibleCommand { get; }

        public ICommand InvertSelectionVisibleCommand { get; }

        public ICommand ToggleAllVisibleFamilySelectionCommand { get; }

        public ICommand ToggleAllVisibleMappingSelectionCommand { get; }

        public ICommand SelectAllVisibleMappingCommand { get; }

        public ICommand ClearSelectionVisibleMappingCommand { get; }

        public ICommand InvertSelectionVisibleMappingCommand { get; }

        public ICommand UndoCommand { get; }

        public ICommand ApplyRenameCommand { get; }

        public ICommand ApplyPrefixCommand { get; }

        public ICommand ApplySuffixCommand { get; }

        public ICommand ApplyFindReplaceCommand { get; }

        public ICommand ApplyUppercaseCommand { get; }

        public ICommand ApplyLowercaseCommand { get; }

        public ICommand ApplyTitleCaseCommand { get; }

        public ICommand ClearNewNamesCommand { get; }

        public ICommand CloseCommand { get; }

        public event EventHandler RequestClose;

        public event PropertyChangedEventHandler PropertyChanged;

        private void Refresh()
        {
            LoadSchedules();
            LoadFamilies();
            LoadMappingRows();
        }

        private void ValidateRows()
        {
            _familyRenameValidationService.Validate(Families);
            RefreshFamilyViewAndCounters();
        }

        private void ValidateMappingRows()
        {
            _mappingRenameValidationService.Validate(MappingRows);
            MappingRowsView.Refresh();
            UpdateMappingCounters();
        }

        private void ExecuteFamiliesImport()
        {
            if (_familiesImportFormat == ImportFormat.Xlsx)
            {
                ImportFamiliesXlsx();
                return;
            }

            ImportCsv();
        }

        private void SetFamiliesImportFormat(ImportFormat format)
        {
            if (_familiesImportFormat != format)
            {
                _familiesImportFormat = format;
                OnPropertyChanged(nameof(FamiliesImportFormat));
                OnPropertyChanged(nameof(FamiliesImportModeLabel));
            }
        }

        private void ExecuteMappingImport()
        {
            if (_mappingImportFormat == ImportFormat.Xlsx)
            {
                ImportMappingXlsx();
                return;
            }

            ImportMappingCsv();
        }

        private void SetMappingImportFormat(ImportFormat format)
        {
            if (_mappingImportFormat != format)
            {
                _mappingImportFormat = format;
                OnPropertyChanged(nameof(MappingImportFormat));
                OnPropertyChanged(nameof(MappingImportModeLabel));
            }
        }

        private static string GetImportModeLabel(ImportFormat format)
        {
            if (format == ImportFormat.Xlsx)
            {
                return "XLSX";
            }

            return "CSV";
        }

        private void ImportCsv()
        {
            OpenFileDialog dialog = new OpenFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*"
            };

            bool? dialogResult = dialog.ShowDialog();
            if (dialogResult != true)
            {
                return;
            }

            List<CsvFamilyRenameItem> importedItems = _csvImportService.ImportFamilyRenameCsv(dialog.FileName);
            ApplyFamilyImportItems(importedItems);
        }

        private void ImportFamiliesXlsx()
        {
            OpenFileDialog dialog = new OpenFileDialog
            {
                Filter = "Excel files (*.xlsx)|*.xlsx",
                DefaultExt = ".xlsx"
            };

            bool? dialogResult = dialog.ShowDialog();
            if (dialogResult != true)
            {
                return;
            }

            ZimovetsPluginLibrary.Parameters.Import.Models.ImportTable importTable =
                _excelImportService.Import(dialog.FileName);
            List<CsvFamilyRenameItem> importedItems = _importTableMapper.MapFamilyImportTable(importTable);
            ApplyFamilyImportItems(importedItems);
        }

        private void ApplyFamilyImportItems(List<CsvFamilyRenameItem> importedItems)
        {
            FamilyImportProposalResult result = new FamilyImportProposalService().Apply(Families, importedItems);
            ValidateRows();
            MessageBox.Show(
                result.Message,
                "Solo · Family Renamer",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        private void ExecuteFamiliesExport()
        {
            if (_familiesExportFormat == ExportFormat.Xlsx)
            {
                ExportFamiliesXlsx();
                return;
            }

            ExportCsv();
        }

        private void SetFamiliesExportFormat(ExportFormat format)
        {
            if (_familiesExportFormat != format)
            {
                _familiesExportFormat = format;
                OnPropertyChanged(nameof(FamiliesExportFormat));
                OnPropertyChanged(nameof(FamiliesExportModeLabel));
            }
        }

        private void ExecuteMappingExport()
        {
            if (_mappingExportFormat == ExportFormat.Xlsx)
            {
                ExportMappingXlsx();
                return;
            }

            ExportMappingCsv();
        }

        private void SetMappingExportFormat(ExportFormat format)
        {
            if (_mappingExportFormat != format)
            {
                _mappingExportFormat = format;
                OnPropertyChanged(nameof(MappingExportFormat));
                OnPropertyChanged(nameof(MappingExportModeLabel));
            }
        }

        private static string GetExportModeLabel(ExportFormat format)
        {
            if (format == ExportFormat.Xlsx)
            {
                return "XLSX";
            }

            return "CSV";
        }

        private void ExportCsv()
        {
            List<FamilyRenameRow> visibleRows = FamiliesView.Cast<FamilyRenameRow>().ToList();
            if (visibleRows.Count == 0)
            {
                MessageBox.Show(
                    "No family rows to export.",
                    "Solo · Family Renamer",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            string projectName = _document != null ? _document.Title : string.Empty;
            ExportTable table = _familyCsvTemplateExportTableBuilder.BuildFamilyCsvTemplate(visibleRows, projectName);
            _exportOrchestrator.ExportCsv(table, "FamilyRenameTemplate.csv", "CSV template exported successfully.");
        }

        private void ExportFamiliesXlsx()
        {
            List<FamilyRenameRow> visibleRows = FamiliesView.Cast<FamilyRenameRow>().ToList();
            if (visibleRows.Count == 0)
            {
                MessageBox.Show(
                    "No family rows to export.",
                    "Solo · Family Renamer",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            string projectName = _document != null ? _document.Title : string.Empty;
            ExportTable table = _familyExcelExportTableBuilder.BuildCurrentFamiliesTable(visibleRows, projectName);
            _exportOrchestrator.ExportExcel(table, "Families.xlsx", "Families", "Families XLSX exported successfully.");
        }

        private void ImportMappingCsv()
        {
            OpenFileDialog dialog = new OpenFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*"
            };

            bool? dialogResult = dialog.ShowDialog();
            if (dialogResult != true)
            {
                return;
            }

            List<MappingCsvItem> importedItems = _mappingCsvImportService.ImportMappingCsv(dialog.FileName);
            ApplyMappingImportItems(importedItems);
        }

        private void ImportMappingXlsx()
        {
            OpenFileDialog dialog = new OpenFileDialog
            {
                Filter = "Excel files (*.xlsx)|*.xlsx",
                DefaultExt = ".xlsx"
            };

            bool? dialogResult = dialog.ShowDialog();
            if (dialogResult != true)
            {
                return;
            }

            ZimovetsPluginLibrary.Parameters.Import.Models.ImportTable importTable =
                _excelImportService.Import(dialog.FileName);
            List<MappingCsvItem> importedItems = _importTableMapper.MapMappingImportTable(importTable);
            ApplyMappingImportItems(importedItems);
        }

        private void ApplyMappingImportItems(List<MappingCsvItem> importedItems)
        {
            MappingImportProposalResult result = new MappingImportProposalService().Apply(MappingRows, importedItems);
            MappingRowsView.Refresh();
            UpdateMappingCounters();
            MessageBox.Show(
                result.Message,
                "Solo · Family Renamer",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        private void ExportMappingCsv()
        {
            List<MappingRenameRow> visibleRows = MappingRowsView.Cast<MappingRenameRow>().ToList();
            if (visibleRows.Count == 0)
            {
                MessageBox.Show(
                    "No mapping rows to export.",
                    "Solo · Family Renamer",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            string projectName = _document != null ? _document.Title : string.Empty;
            ExportTable table = _mappingCsvTemplateExportTableBuilder.BuildMappingCsvTemplate(visibleRows, projectName);
            _exportOrchestrator.ExportCsv(table, "MappingRenameTemplate.csv", "Mapping CSV exported successfully.");
        }

        private void ExportMappingXlsx()
        {
            List<MappingRenameRow> visibleRows = MappingRowsView.Cast<MappingRenameRow>().ToList();
            if (visibleRows.Count == 0)
            {
                MessageBox.Show(
                    "No mapping rows to export.",
                    "Solo · Family Renamer",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            string projectName = _document != null ? _document.Title : string.Empty;
            ExportTable table = _mappingExcelExportTableBuilder.BuildCurrentMappingTable(visibleRows, projectName);
            _exportOrchestrator.ExportExcel(table, "MappingTable.xlsx", "Mapping Table", "Mapping XLSX exported successfully.");
        }

        private void ApplyMappingRename()
        {
            ValidateMappingRows();

            List<MappingRenameRow> okRows = MappingRows.Where(row => row.Status == "OK").ToList();
            if (okRows.Count == 0)
            {
                MessageBox.Show(
                    "No valid mapping rows to apply.",
                    "Solo · Family Renamer",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            string confirmationMessage = BuildMappingRenameConfirmationMessage(okRows);
            MessageBoxResult result = MessageBox.Show(
                confirmationMessage,
                "Solo · Family Renamer",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
            {
                return;
            }

            List<MappingRenameHistoryItem> mappingHistory = BuildMappingRenameHistory(okRows);
            MappingRenameResult renameResult = _mappingRenameService.Apply(_document, MappingRows.ToList());
            if (renameResult.RenamedFamiliesCount > 0 || renameResult.RenamedTypesCount > 0)
            {
                _lastMappingRenameHistory = mappingHistory;
            }

            string resultMessage = BuildMappingRenameResultMessage(renameResult);
            MessageBox.Show(
                resultMessage,
                "Solo · Family Renamer",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            LoadFamilies();
            LoadMappingRows();
        }

        private void UndoMappingRename()
        {
            if (_lastMappingRenameHistory == null || _lastMappingRenameHistory.Count == 0)
            {
                MessageBox.Show(
                    "Nothing to undo for Mapping Table.",
                    "Solo · Family Renamer",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            MessageBoxResult result = MessageBox.Show(
                "Undo last mapping rename?",
                "Solo · Family Renamer",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
            {
                return;
            }

            MappingRenameResult undoResult = _mappingUndoRenameService.Undo(_document, _lastMappingRenameHistory);
            MessageBox.Show(
                BuildMappingUndoResultMessage(undoResult),
                "Solo · Family Renamer",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            _lastMappingRenameHistory = null;
            LoadFamilies();
            LoadMappingRows();
        }

        private void ApplyRename()
        {
            ValidateRows();

            List<FamilyRenameRow> okRows = Families.Where(row => row.Status == "OK").ToList();
            if (okRows.Count == 0)
            {
                MessageBox.Show(
                    "No valid rows to rename.",
                    "Solo · Family Renamer",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            string confirmationMessage = BuildRenameConfirmationMessage(okRows);
            MessageBoxResult result = MessageBox.Show(
                confirmationMessage,
                "Solo · Family Renamer",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
            {
                return;
            }

            List<FamilyRenameRow> rowsBeforeRefresh = Families.ToList();
            List<RenameHistoryItem> renameHistory = BuildRenameHistory(rowsBeforeRefresh);
            int renamedCount = _familyRenameService.Rename(_document, rowsBeforeRefresh);
            if (renamedCount > 0)
            {
                _lastRenameHistory = renameHistory;
            }

            string resultMessage = BuildRenameResultMessage(renamedCount, rowsBeforeRefresh);
            MessageBox.Show(
                resultMessage,
                "Solo · Family Renamer",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            LoadFamilies();
        }

        private void UndoLastRename()
        {
            if (_lastRenameHistory == null || _lastRenameHistory.Count == 0)
            {
                MessageBox.Show(
                    "Nothing to undo.",
                    "Solo · Family Renamer",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            MessageBoxResult result = MessageBox.Show(
                string.Format("Undo last rename for {0} families?", _lastRenameHistory.Count),
                "Solo · Family Renamer",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
            {
                return;
            }

            int restoredCount = _undoRenameService.Undo(_document, _lastRenameHistory);
            MessageBox.Show(
                string.Format("Undo completed. Restored {0} families.", restoredCount),
                "Solo · Family Renamer",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            _lastRenameHistory = null;
            LoadFamilies();
        }

        private static List<RenameHistoryItem> BuildRenameHistory(IList<FamilyRenameRow> rows)
        {
            var history = new List<RenameHistoryItem>();
            foreach (FamilyRenameRow row in rows)
            {
                if (row.Status != "OK" || row.FamilyId == null)
                {
                    continue;
                }

                history.Add(new RenameHistoryItem
                {
                    FamilyId = row.FamilyId,
                    OldFamilyName = row.FamilyName ?? string.Empty,
                    NewFamilyName = row.NewFamilyName == null ? string.Empty : row.NewFamilyName.Trim()
                });
            }

            return history;
        }

        private string BuildRenameConfirmationMessage(IList<FamilyRenameRow> okRows)
        {
            var messageBuilder = new StringBuilder();
            messageBuilder.AppendLine(string.Format("Rename {0} families?", okRows.Count));
            messageBuilder.AppendLine();
            messageBuilder.AppendLine("First 10 changes:");

            int displayCount = Math.Min(10, okRows.Count);
            for (int index = 0; index < displayCount; index++)
            {
                FamilyRenameRow row = okRows[index];
                string oldName = row.FamilyName ?? string.Empty;
                string newName = row.NewFamilyName == null ? string.Empty : row.NewFamilyName.Trim();
                messageBuilder.AppendLine(string.Format("{0} -> {1}", oldName, newName));
            }

            if (okRows.Count > 10)
            {
                messageBuilder.AppendLine(string.Format("...and {0} more", okRows.Count - 10));
            }

            return messageBuilder.ToString().TrimEnd();
        }

        private string BuildRenameResultMessage(int renamedCount, IList<FamilyRenameRow> rowsBeforeRefresh)
        {
            int emptyNewNameCount = rowsBeforeRefresh.Count(row => row.Status == "Empty new name");
            int noChangeCount = rowsBeforeRefresh.Count(row => row.Status == "No change");
            int nameAlreadyExistsCount = rowsBeforeRefresh.Count(row => row.Status == "Name already exists");
            int duplicateNewNameCount = rowsBeforeRefresh.Count(row => row.Status == "Duplicate new name");
            int invalidCharactersCount = rowsBeforeRefresh.Count(row => row.Status == "Invalid characters");
            int notSelectedCount = rowsBeforeRefresh.Count(row => row.Status == "Not selected");

            var messageBuilder = new StringBuilder();
            messageBuilder.AppendLine(string.Format("Renamed {0} families.", renamedCount));
            messageBuilder.AppendLine();
            messageBuilder.AppendLine("Skipped:");
            messageBuilder.AppendLine(string.Format("Empty new name: {0}", emptyNewNameCount));
            messageBuilder.AppendLine(string.Format("No change: {0}", noChangeCount));
            messageBuilder.AppendLine(string.Format("Name already exists: {0}", nameAlreadyExistsCount));
            messageBuilder.AppendLine(string.Format("Duplicate new name: {0}", duplicateNewNameCount));
            messageBuilder.AppendLine(string.Format("Invalid characters: {0}", invalidCharactersCount));
            messageBuilder.AppendLine(string.Format("Not selected: {0}", notSelectedCount));

            return messageBuilder.ToString().TrimEnd();
        }

        private string BuildMappingRenameConfirmationMessage(IList<MappingRenameRow> okRows)
        {
            int familiesToRenameCount = 0;
            int typesToRenameCount = 0;
            var changeLines = new List<string>();
            var seenFamilies = new HashSet<Family>();

            foreach (MappingRenameRow row in okRows)
            {
                string trimmedNewFamilyName = row.NewFamilyName == null ? string.Empty : row.NewFamilyName.Trim();
                if (row.FamilyReference != null
                    && !string.IsNullOrEmpty(trimmedNewFamilyName)
                    && !string.Equals(trimmedNewFamilyName, row.FamilyName ?? string.Empty, StringComparison.OrdinalIgnoreCase)
                    && seenFamilies.Add(row.FamilyReference))
                {
                    familiesToRenameCount++;
                    changeLines.Add(string.Format(
                        "Family: {0} -> {1}",
                        row.FamilyName ?? string.Empty,
                        trimmedNewFamilyName));
                }

                string trimmedNewTypeName = row.NewTypeName == null ? string.Empty : row.NewTypeName.Trim();
                if (!string.IsNullOrEmpty(trimmedNewTypeName)
                    && !string.Equals(trimmedNewTypeName, row.TypeName ?? string.Empty, StringComparison.OrdinalIgnoreCase))
                {
                    typesToRenameCount++;
                    changeLines.Add(string.Format(
                        "Type: {0} / {1} -> {2}",
                        row.FamilyName ?? string.Empty,
                        row.TypeName ?? string.Empty,
                        trimmedNewTypeName));
                }
            }

            var messageBuilder = new StringBuilder();
            messageBuilder.AppendLine("Apply mapping rename?");
            messageBuilder.AppendLine();
            messageBuilder.AppendLine(string.Format("Families to rename: {0}", familiesToRenameCount));
            messageBuilder.AppendLine(string.Format("Types to rename: {0}", typesToRenameCount));
            messageBuilder.AppendLine();
            messageBuilder.AppendLine("First 10 changes:");

            int displayCount = Math.Min(10, changeLines.Count);
            for (int index = 0; index < displayCount; index++)
            {
                messageBuilder.AppendLine(changeLines[index]);
            }

            if (changeLines.Count > 10)
            {
                messageBuilder.AppendLine(string.Format("...and {0} more", changeLines.Count - 10));
            }

            return messageBuilder.ToString().TrimEnd();
        }

        private static string BuildMappingRenameResultMessage(MappingRenameResult renameResult)
        {
            var messageBuilder = new StringBuilder();
            messageBuilder.AppendLine("Mapping rename completed.");
            messageBuilder.AppendLine();
            messageBuilder.AppendLine(string.Format("Renamed families: {0}", renameResult.RenamedFamiliesCount));
            messageBuilder.AppendLine(string.Format("Renamed types: {0}", renameResult.RenamedTypesCount));
            return messageBuilder.ToString().TrimEnd();
        }

        private static string BuildMappingUndoResultMessage(MappingRenameResult undoResult)
        {
            var messageBuilder = new StringBuilder();
            messageBuilder.AppendLine("Mapping undo completed.");
            messageBuilder.AppendLine();
            messageBuilder.AppendLine(string.Format("Restored families: {0}", undoResult.RenamedFamiliesCount));
            messageBuilder.AppendLine(string.Format("Restored types: {0}", undoResult.RenamedTypesCount));
            return messageBuilder.ToString().TrimEnd();
        }

        private static List<MappingRenameHistoryItem> BuildMappingRenameHistory(IList<MappingRenameRow> okRows)
        {
            var history = new List<MappingRenameHistoryItem>();
            var seenFamilies = new HashSet<Family>();

            foreach (MappingRenameRow row in okRows)
            {
                string trimmedNewFamilyName = row.NewFamilyName == null ? string.Empty : row.NewFamilyName.Trim();
                if (row.FamilyReference != null
                    && row.FamilyId != null
                    && !string.IsNullOrEmpty(trimmedNewFamilyName)
                    && !string.Equals(trimmedNewFamilyName, row.FamilyName ?? string.Empty, StringComparison.OrdinalIgnoreCase)
                    && seenFamilies.Add(row.FamilyReference))
                {
                    history.Add(new MappingRenameHistoryItem
                    {
                        ElementId = row.FamilyId,
                        OldName = row.FamilyName ?? string.Empty,
                        NewName = trimmedNewFamilyName,
                        RenameKind = "Family"
                    });
                }
            }

            foreach (MappingRenameRow row in okRows)
            {
                string trimmedNewTypeName = row.NewTypeName == null ? string.Empty : row.NewTypeName.Trim();
                if (row.TypeId == null
                    || string.IsNullOrEmpty(trimmedNewTypeName)
                    || string.Equals(trimmedNewTypeName, row.TypeName ?? string.Empty, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                history.Add(new MappingRenameHistoryItem
                {
                    ElementId = row.TypeId,
                    OldName = row.TypeName ?? string.Empty,
                    NewName = trimmedNewTypeName,
                    RenameKind = "Type"
                });
            }

            return history;
        }

        private void LoadSchedules()
        {
            ElementId previousScheduleId = IsSourceScheduleVisible && _selectedSchedule != null
                ? _selectedSchedule.Id
                : null;
            Schedules.Clear();
            foreach (ScheduleInfo schedule in _scheduleCollectorService.GetSchedules(_document))
            {
                Schedules.Add(schedule);
            }

            if (!IsSourceScheduleVisible)
            {
                _selectedSchedule = null;
                OnPropertyChanged(nameof(SelectedSchedule));
            }
            else if (previousScheduleId != null)
            {
                ScheduleInfo restoredSchedule = null;
                foreach (ScheduleInfo schedule in Schedules)
                {
                    if (schedule.Id == previousScheduleId)
                    {
                        restoredSchedule = schedule;
                        break;
                    }
                }

                _selectedSchedule = restoredSchedule;
                OnPropertyChanged(nameof(SelectedSchedule));
            }

            RebuildScheduleTypeFilter();
        }

        private void RebuildScheduleTypeFilter()
        {
            if (!IsSourceScheduleVisible || _selectedSchedule == null || _selectedSchedule.Schedule == null)
            {
                _scheduleTypeIds = null;
                return;
            }

            _scheduleTypeIds = _scheduleTypeFilterService.GetTypeIdsFromSchedule(
                _document,
                _selectedSchedule.Schedule);
        }

        private void LoadFamilies()
        {
            DetachFamilyRowHandlers();
            Families.Clear();
            foreach (FamilyRenameRow row in _familyCollectorService.GetFamilyRows(_document))
            {
                AttachFamilyRowHandler(row);
                Families.Add(row);
            }

            FamiliesView.Refresh();
            UpdateCounters();
        }

        private void LoadMappingRows()
        {
            DetachMappingRowHandlers();
            MappingRows.Clear();
            foreach (MappingRenameRow row in _mappingTableCollectorService.GetMappingRows(_document))
            {
                AttachMappingRowHandler(row);
                MappingRows.Add(row);
            }

            UpdateCategoryOptions();
            MappingRowsView.Refresh();
            UpdateMappingCounters();
        }

        private void UpdateCategoryOptions()
        {
            string previousSelection = SelectedCategory;
            CategoryOptions.Clear();
            CategoryOptions.Add(AllCategories);

            IEnumerable<string> familyCategories = Families.Select(row => row.CategoryName ?? string.Empty);
            IEnumerable<string> mappingCategories = MappingRows.Select(row => row.CategoryName ?? string.Empty);

            foreach (string categoryName in familyCategories
                .Concat(mappingCategories)
                .Distinct()
                .OrderBy(name => name))
            {
                CategoryOptions.Add(categoryName);
            }

            if (!string.IsNullOrEmpty(previousSelection) && CategoryOptions.Contains(previousSelection))
            {
                _selectedCategory = previousSelection;
            }
            else
            {
                _selectedCategory = AllCategories;
            }

            OnPropertyChanged(nameof(SelectedCategory));
        }

        private void AttachFamilyRowHandler(FamilyRenameRow row)
        {
            row.PropertyChanged += OnFamilyRowPropertyChanged;
        }

        private void DetachFamilyRowHandlers()
        {
            foreach (FamilyRenameRow row in Families)
            {
                row.PropertyChanged -= OnFamilyRowPropertyChanged;
            }
        }

        private void OnFamilyRowPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(FamilyRenameRow.IsSelected))
            {
                if (!_isBulkUpdatingFamilySelection)
                {
                    UpdateFamilyMasterSelectionState();
                }

                UpdateCounters();
                return;
            }

            if (e.PropertyName == nameof(FamilyRenameRow.Status))
            {
                UpdateCounters();
                return;
            }

            if (e.PropertyName == nameof(FamilyRenameRow.NewFamilyName)
                && !string.IsNullOrWhiteSpace(SearchText))
            {
                FamiliesView.Refresh();
                UpdateCounters();
            }
        }

        private void AttachMappingRowHandler(MappingRenameRow row)
        {
            row.PropertyChanged += OnMappingRowPropertyChanged;
        }

        private void DetachMappingRowHandlers()
        {
            foreach (MappingRenameRow row in MappingRows)
            {
                row.PropertyChanged -= OnMappingRowPropertyChanged;
            }
        }

        private void OnMappingRowPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MappingRenameRow.IsSelected))
            {
                if (!_isBulkUpdatingMappingSelection)
                {
                    UpdateAllVisibleMappingSelectedState();
                    UpdateMappingCounters();
                }

                return;
            }

            if (e.PropertyName == nameof(MappingRenameRow.Status))
            {
                UpdateMappingCounters();
                return;
            }

            if (e.PropertyName == nameof(MappingRenameRow.NewFamilyName)
                || e.PropertyName == nameof(MappingRenameRow.NewTypeName))
            {
                if (!string.IsNullOrWhiteSpace(SearchText))
                {
                    MappingRowsView.Refresh();
                }

                UpdateMappingCounters();
            }
        }

        private void RefreshFamilyViewAndCounters()
        {
            FamiliesView.Refresh();
            MappingRowsView.Refresh();
            UpdateCounters();
            UpdateFamilyMasterSelectionState();
            UpdateMappingCounters();
        }

        private void SelectAllVisible()
        {
            ApplyVisibleFamilySelection(row => row.IsSelected = true);
        }

        private void ClearSelectionVisible()
        {
            ApplyVisibleFamilySelection(row => row.IsSelected = false);
        }

        private void InvertSelectionVisible()
        {
            ApplyVisibleFamilySelection(row => row.IsSelected = !row.IsSelected);
        }

        private void ToggleAllVisibleFamilySelection()
        {
            bool selectAll = _isAllVisibleFamiliesSelected != true;
            ApplyVisibleFamilySelection(row => row.IsSelected = selectAll);
        }

        private void ApplyVisibleFamilySelection(Action<FamilyRenameRow> updateRow)
        {
            _isBulkUpdatingFamilySelection = true;
            try
            {
                foreach (FamilyRenameRow row in GetVisibleRows())
                {
                    updateRow(row);
                }
            }
            finally
            {
                _isBulkUpdatingFamilySelection = false;
            }

            UpdateFamilyMasterSelectionState();
            UpdateCounters();
        }

        private void UpdateFamilyMasterSelectionState()
        {
            List<FamilyRenameRow> visibleRows = GetVisibleRows();
            bool? newValue;
            if (visibleRows.Count == 0)
            {
                newValue = false;
            }
            else
            {
                int selectedCount = visibleRows.Count(row => row.IsSelected);
                if (selectedCount == 0)
                {
                    newValue = false;
                }
                else if (selectedCount == visibleRows.Count)
                {
                    newValue = true;
                }
                else
                {
                    newValue = null;
                }
            }

            if (_isAllVisibleFamiliesSelected == newValue)
            {
                return;
            }

            _isAllVisibleFamiliesSelected = newValue;
            OnPropertyChanged(nameof(IsAllVisibleFamiliesSelected));
        }

        private void ToggleAllVisibleMappingSelection()
        {
            bool selectAll = _isAllVisibleMappingSelected != true;
            ApplyVisibleMappingSelection(row => row.IsSelected = selectAll);
        }

        private void SelectAllVisibleMapping()
        {
            ApplyVisibleMappingSelection(row => row.IsSelected = true);
        }

        private void ClearSelectionVisibleMapping()
        {
            ApplyVisibleMappingSelection(row => row.IsSelected = false);
        }

        private void InvertSelectionVisibleMapping()
        {
            ApplyVisibleMappingSelection(row => row.IsSelected = !row.IsSelected);
        }

        private void ApplyVisibleMappingSelection(Action<MappingRenameRow> updateRow)
        {
            _isBulkUpdatingMappingSelection = true;
            try
            {
                foreach (MappingRenameRow row in GetVisibleMappingRows())
                {
                    updateRow(row);
                }
            }
            finally
            {
                _isBulkUpdatingMappingSelection = false;
            }

            UpdateAllVisibleMappingSelectedState();
            UpdateMappingCounters();
        }

        private List<FamilyRenameRow> GetVisibleRows()
        {
            return FamiliesView.Cast<FamilyRenameRow>().ToList();
        }

        private List<MappingRenameRow> GetVisibleMappingRows()
        {
            return MappingRowsView.Cast<MappingRenameRow>().ToList();
        }

        private void RefreshMappingViewAndCounters()
        {
            MappingRowsView.Refresh();
            UpdateMappingCounters();
        }

        public void OnMappingClipboardOperationCompleted()
        {
            RefreshMappingViewAndCounters();
        }

        private void UpdateAllVisibleMappingSelectedState()
        {
            List<MappingRenameRow> visibleRows = GetVisibleMappingRows();
            bool? newValue;
            if (visibleRows.Count == 0)
            {
                newValue = false;
            }
            else
            {
                int selectedCount = visibleRows.Count(row => row.IsSelected);
                if (selectedCount == 0)
                {
                    newValue = false;
                }
                else if (selectedCount == visibleRows.Count)
                {
                    newValue = true;
                }
                else
                {
                    newValue = null;
                }
            }

            if (_isAllVisibleMappingSelected == newValue)
            {
                return;
            }

            _isAllVisibleMappingSelected = newValue;
            OnPropertyChanged(nameof(IsAllVisibleMappingSelected));
        }

        private IEnumerable<FamilyRenameRow> GetFamilyToolTargetRows()
        {
            List<FamilyRenameRow> visibleRows = FamiliesView.Cast<FamilyRenameRow>().ToList();
            if (SelectedToolRowMode == ToolRowMode.All)
            {
                return visibleRows;
            }

            return visibleRows.Where(row => row.IsSelected);
        }

        private IEnumerable<MappingRenameRow> GetMappingToolTargetRows()
        {
            List<MappingRenameRow> visibleRows = MappingRowsView.Cast<MappingRenameRow>().ToList();
            if (SelectedToolRowMode == ToolRowMode.All)
            {
                return visibleRows;
            }

            return visibleRows.Where(row => row.IsSelected);
        }

        private bool ShouldApplyToRow(FamilyRenameRow row)
        {
            if (FillOnlyEmptyNewNames)
            {
                return string.IsNullOrWhiteSpace(row.NewFamilyName);
            }

            return true;
        }

        private static string GetBaseName(FamilyRenameRow row)
        {
            if (!string.IsNullOrWhiteSpace(row.NewFamilyName))
            {
                return row.NewFamilyName;
            }

            return row.FamilyName ?? string.Empty;
        }

        private void ApplyPrefix()
        {
            if (string.IsNullOrEmpty(PrefixText))
            {
                return;
            }

            if (SelectedTabIndex == MappingTabIndex)
            {
                ApplyMappingPrefix();
                return;
            }

            ApplyFamilyPrefix();
        }

        private void ApplyFamilyPrefix()
        {
            foreach (FamilyRenameRow row in GetFamilyToolTargetRows())
            {
                if (!ShouldApplyToRow(row))
                {
                    continue;
                }

                row.NewFamilyName = PrefixText + GetBaseName(row);
            }

            RefreshFamilyViewAndCounters();
        }

        private void ApplyMappingPrefix()
        {
            foreach (MappingRenameRow row in GetMappingToolTargetRows())
            {
                ApplyMappingFamilyField(
                    row,
                    value => row.NewFamilyName = PrefixText + value,
                    GetMappingFamilyBaseName);
                ApplyMappingTypeField(
                    row,
                    value => row.NewTypeName = PrefixText + value,
                    GetMappingTypeBaseName);
            }

            RefreshMappingViewAndCounters();
        }

        private void ApplySuffix()
        {
            if (string.IsNullOrEmpty(SuffixText))
            {
                return;
            }

            if (SelectedTabIndex == MappingTabIndex)
            {
                ApplyMappingSuffix();
                return;
            }

            ApplyFamilySuffix();
        }

        private void ApplyFamilySuffix()
        {
            foreach (FamilyRenameRow row in GetFamilyToolTargetRows())
            {
                if (!ShouldApplyToRow(row))
                {
                    continue;
                }

                row.NewFamilyName = GetBaseName(row) + SuffixText;
            }

            RefreshFamilyViewAndCounters();
        }

        private void ApplyMappingSuffix()
        {
            foreach (MappingRenameRow row in GetMappingToolTargetRows())
            {
                ApplyMappingFamilyField(
                    row,
                    value => row.NewFamilyName = value + SuffixText,
                    GetMappingFamilyBaseName);
                ApplyMappingTypeField(
                    row,
                    value => row.NewTypeName = value + SuffixText,
                    GetMappingTypeBaseName);
            }

            RefreshMappingViewAndCounters();
        }

        private void ApplyFindReplace()
        {
            if (string.IsNullOrEmpty(FindText))
            {
                return;
            }

            if (SelectedTabIndex == MappingTabIndex)
            {
                ApplyMappingFindReplace();
                return;
            }

            ApplyFamilyFindReplace();
        }

        private void ApplyFamilyFindReplace()
        {
            string replaceText = ReplaceText ?? string.Empty;
            foreach (FamilyRenameRow row in GetFamilyToolTargetRows())
            {
                if (!ShouldApplyToRow(row))
                {
                    continue;
                }

                string baseName = GetBaseName(row);
                if (!baseName.Contains(FindText))
                {
                    continue;
                }

                row.NewFamilyName = baseName.Replace(FindText, replaceText);
            }

            RefreshFamilyViewAndCounters();
        }

        private void ApplyMappingFindReplace()
        {
            string replaceText = ReplaceText ?? string.Empty;
            foreach (MappingRenameRow row in GetMappingToolTargetRows())
            {
                ApplyMappingFamilyField(
                    row,
                    value =>
                    {
                        if (!value.Contains(FindText))
                        {
                            return;
                        }

                        row.NewFamilyName = value.Replace(FindText, replaceText);
                    },
                    GetMappingFamilyBaseName);
                ApplyMappingTypeField(
                    row,
                    value =>
                    {
                        if (!value.Contains(FindText))
                        {
                            return;
                        }

                        row.NewTypeName = value.Replace(FindText, replaceText);
                    },
                    GetMappingTypeBaseName);
            }

            RefreshMappingViewAndCounters();
        }

        private void ApplyUppercase()
        {
            ApplyTextCase(TextCaseMode.Upper);
        }

        private void ApplyLowercase()
        {
            ApplyTextCase(TextCaseMode.Lower);
        }

        private void ApplyTitleCase()
        {
            ApplyTextCase(TextCaseMode.Title);
        }

        private void ApplyTextCase(TextCaseMode mode)
        {
            if (IsMappingTabSelected)
            {
                ApplyMappingTextCase(mode);
            }
            else
            {
                ApplyFamilyTextCase(mode);
            }
        }

        private void ApplyFamilyTextCase(TextCaseMode mode)
        {
            foreach (FamilyRenameRow row in GetFamilyToolTargetRows())
            {
                string baseName = GetFamilyTextCaseBaseName(row);
                row.NewFamilyName = TextCaseConversionService.Convert(baseName, mode);
            }

            RefreshFamilyViewAndCounters();
        }

        private void ApplyMappingTextCase(TextCaseMode mode)
        {
            foreach (MappingRenameRow row in GetMappingToolTargetRows())
            {
                ApplyMappingFamilyTextCase(row, mode);
                ApplyMappingTypeTextCase(row, mode);
            }

            RefreshMappingViewAndCounters();
        }

        private void ApplyMappingFamilyTextCase(MappingRenameRow row, TextCaseMode mode)
        {
            if (SelectedMappingTarget != MappingTargetMode.Family
                && SelectedMappingTarget != MappingTargetMode.Both)
            {
                return;
            }

            string baseName = GetMappingFamilyTextCaseBaseName(row);
            row.NewFamilyName = TextCaseConversionService.Convert(baseName, mode);
        }

        private void ApplyMappingTypeTextCase(MappingRenameRow row, TextCaseMode mode)
        {
            if (SelectedMappingTarget != MappingTargetMode.Type
                && SelectedMappingTarget != MappingTargetMode.Both)
            {
                return;
            }

            string baseName = GetMappingTypeTextCaseBaseName(row);
            row.NewTypeName = TextCaseConversionService.Convert(baseName, mode);
        }

        private static string GetFamilyTextCaseBaseName(FamilyRenameRow row)
        {
            return GetBaseName(row);
        }

        private static string GetMappingFamilyTextCaseBaseName(MappingRenameRow row)
        {
            return GetMappingFamilyBaseName(row);
        }

        private static string GetMappingTypeTextCaseBaseName(MappingRenameRow row)
        {
            return GetMappingTypeBaseName(row);
        }

        private void ClearNewNames()
        {
            if (SelectedTabIndex == MappingTabIndex)
            {
                ApplyMappingClearNewNames();
                return;
            }

            foreach (FamilyRenameRow row in GetFamilyToolTargetRows())
            {
                row.NewFamilyName = string.Empty;
            }

            RefreshFamilyViewAndCounters();
        }

        private void ApplyMappingClearNewNames()
        {
            foreach (MappingRenameRow row in GetMappingToolTargetRows())
            {
                if (ShouldApplyToMappingFamilyName(row)
                    && (SelectedMappingTarget == MappingTargetMode.Family
                        || SelectedMappingTarget == MappingTargetMode.Both))
                {
                    row.NewFamilyName = string.Empty;
                }

                if (ShouldApplyToMappingTypeName(row)
                    && (SelectedMappingTarget == MappingTargetMode.Type
                        || SelectedMappingTarget == MappingTargetMode.Both))
                {
                    row.NewTypeName = string.Empty;
                }
            }

            RefreshMappingViewAndCounters();
        }

        private void ApplyMappingFamilyField(
            MappingRenameRow row,
            Action<string> apply,
            Func<MappingRenameRow, string> getBaseName)
        {
            if (!ShouldApplyToMappingFamilyName(row))
            {
                return;
            }

            if (SelectedMappingTarget != MappingTargetMode.Family
                && SelectedMappingTarget != MappingTargetMode.Both)
            {
                return;
            }

            apply(getBaseName(row));
        }

        private void ApplyMappingTypeField(
            MappingRenameRow row,
            Action<string> apply,
            Func<MappingRenameRow, string> getBaseName)
        {
            if (!ShouldApplyToMappingTypeName(row))
            {
                return;
            }

            if (SelectedMappingTarget != MappingTargetMode.Type
                && SelectedMappingTarget != MappingTargetMode.Both)
            {
                return;
            }

            apply(getBaseName(row));
        }

        private bool ShouldApplyToMappingFamilyName(MappingRenameRow row)
        {
            if (FillOnlyEmptyNewNames)
            {
                return string.IsNullOrWhiteSpace(row.NewFamilyName);
            }

            return true;
        }

        private bool ShouldApplyToMappingTypeName(MappingRenameRow row)
        {
            if (FillOnlyEmptyNewNames)
            {
                return string.IsNullOrWhiteSpace(row.NewTypeName);
            }

            return true;
        }

        private static string GetMappingFamilyBaseName(MappingRenameRow row)
        {
            if (!string.IsNullOrWhiteSpace(row.NewFamilyName))
            {
                return row.NewFamilyName;
            }

            return row.FamilyName ?? string.Empty;
        }

        private static string GetMappingTypeBaseName(MappingRenameRow row)
        {
            if (!string.IsNullOrWhiteSpace(row.NewTypeName))
            {
                return row.NewTypeName;
            }

            return row.TypeName ?? string.Empty;
        }

        private bool FilterFamilyRow(object item)
        {
            FamilyRenameRow row = item as FamilyRenameRow;
            if (row == null)
            {
                return false;
            }

            return PassesScopeFilter(row.CountInModel)
                && PassesCategoryFilter(row.CategoryName)
                && PassesFamilySearchFilter(row);
        }

        private bool FilterMappingRow(object item)
        {
            MappingRenameRow row = item as MappingRenameRow;
            if (row == null)
            {
                return false;
            }

            return PassesScheduleFilter(row)
                && PassesScopeFilter(row.CountInModel)
                && PassesCategoryFilter(row.CategoryName)
                && PassesMappingSearchFilter(row);
        }

        private bool PassesScheduleFilter(MappingRenameRow row)
        {
            if (!IsSourceScheduleVisible || _scheduleTypeIds == null)
            {
                return true;
            }

            if (_scheduleTypeIds.Count == 0)
            {
                return false;
            }

            if (row.TypeId == null)
            {
                return false;
            }

            return _scheduleTypeIds.Contains(row.TypeId);
        }

        private bool PassesScopeFilter(int countInModel)
        {
            if (ScopeFilter == ScopeAllFamilies)
            {
                return true;
            }

            if (ScopeFilter == ScopeUsedInModel)
            {
                return countInModel > 0;
            }

            if (ScopeFilter == ScopeUnusedInModel)
            {
                return countInModel == 0;
            }

            return true;
        }

        private bool PassesCategoryFilter(string categoryName)
        {
            if (SelectedCategory == AllCategories)
            {
                return true;
            }

            return string.Equals(categoryName, SelectedCategory, StringComparison.Ordinal);
        }

        private bool PassesFamilySearchFilter(FamilyRenameRow row)
        {
            if (string.IsNullOrWhiteSpace(SearchText))
            {
                return true;
            }

            string searchText = SearchText.Trim();
            return ContainsIgnoreCase(row.FamilyName, searchText)
                || ContainsIgnoreCase(row.NewFamilyName, searchText)
                || ContainsIgnoreCase(row.CategoryName, searchText);
        }

        private bool PassesMappingSearchFilter(MappingRenameRow row)
        {
            if (string.IsNullOrWhiteSpace(SearchText))
            {
                return true;
            }

            string searchText = SearchText.Trim();
            return ContainsIgnoreCase(row.CategoryName, searchText)
                || ContainsIgnoreCase(row.FamilyName, searchText)
                || ContainsIgnoreCase(row.TypeName, searchText)
                || ContainsIgnoreCase(row.NewFamilyName, searchText)
                || ContainsIgnoreCase(row.NewTypeName, searchText);
        }

        private static bool ContainsIgnoreCase(string value, string searchText)
        {
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            return value.IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void UpdateCounters()
        {
            TotalCount = Families.Count;
            var visibleRows = FamiliesView.Cast<FamilyRenameRow>().ToList();
            VisibleCount = visibleRows.Count;
            SelectedCount = visibleRows.Count(row => row.IsSelected);
            ReadyCount = visibleRows.Count(row => row.Status == "OK");
            ErrorCount = visibleRows.Count(row => IsErrorStatus(row.Status));
            OnPropertyChanged(nameof(CountersText));
            if (!_isBulkUpdatingFamilySelection)
            {
                UpdateFamilyMasterSelectionState();
            }
        }

        private void UpdateMappingCounters()
        {
            MappingTotalCount = MappingRows.Count;
            var visibleRows = MappingRowsView.Cast<MappingRenameRow>().ToList();
            MappingVisibleCount = visibleRows.Count;
            MappingSelectedCount = visibleRows.Count(row => row.IsSelected);
            MappingReadyCount = visibleRows.Count(row => row.Status == "OK");
            MappingErrorCount = visibleRows.Count(row => IsMappingErrorStatus(row.Status));
            MappingFamiliesToRenameCount = CountMappingFamiliesToRename();
            MappingTypesToRenameCount = CountMappingTypesToRename();
            MappingErrorRowsCount = visibleRows.Count(row => IsMappingSummaryErrorStatus(row.Status));
            if (!_isBulkUpdatingMappingSelection)
            {
                UpdateAllVisibleMappingSelectedState();
            }
        }

        private int CountMappingFamiliesToRename()
        {
            var familiesToRename = new HashSet<Family>();
            foreach (MappingRenameRow row in MappingRows)
            {
                if (!row.IsSelected
                    || row.Status != "OK"
                    || string.IsNullOrEmpty(row.NewFamilyName)
                    || string.Equals(row.NewFamilyName, row.FamilyName, StringComparison.Ordinal))
                {
                    continue;
                }

                if (row.FamilyReference != null)
                {
                    familiesToRename.Add(row.FamilyReference);
                }
            }

            return familiesToRename.Count;
        }

        private int CountMappingTypesToRename()
        {
            int typesToRenameCount = 0;
            foreach (MappingRenameRow row in MappingRows)
            {
                if (row.IsSelected
                    && row.Status == "OK"
                    && !string.IsNullOrEmpty(row.NewTypeName)
                    && !string.Equals(row.NewTypeName, row.TypeName, StringComparison.Ordinal))
                {
                    typesToRenameCount++;
                }
            }

            return typesToRenameCount;
        }

        private static bool IsMappingSummaryErrorStatus(string status)
        {
            return status == "Invalid characters"
                || status == "Family rename conflict"
                || status == "Type name conflict"
                || status == "Duplicate type mapping";
        }

        private static bool IsMappingErrorStatus(string status)
        {
            if (string.IsNullOrEmpty(status))
            {
                return false;
            }

            if (status == "OK")
            {
                return false;
            }

            if (status == "Not selected"
                || status == "No change"
                || status == "Empty new names")
            {
                return false;
            }

            return true;
        }

        private static bool IsErrorStatus(string status)
        {
            if (string.IsNullOrEmpty(status))
            {
                return false;
            }

            if (status == "OK")
            {
                return false;
            }

            if (status.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            return true;
        }

        private void OnClose()
        {
            if (RequestClose != null)
            {
                RequestClose(this, EventArgs.Empty);
            }
        }

        private void SetProperty(ref int field, int value, [CallerMemberName] string propertyName = null)
        {
            if (field != value)
            {
                field = value;
                OnPropertyChanged(propertyName);
            }
        }

        private void SetStringProperty(ref string field, string value, [CallerMemberName] string propertyName = null)
        {
            if (field != value)
            {
                field = value;
                OnPropertyChanged(propertyName);
            }
        }

        private void SetBoolProperty(ref bool field, bool value, [CallerMemberName] string propertyName = null)
        {
            if (field != value)
            {
                field = value;
                OnPropertyChanged(propertyName);
            }
        }

        private void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null)
            {
                handler(this, new PropertyChangedEventArgs(propertyName));
            }
        }

        private static void ShowPlaceholderMessage(string actionName)
        {
            MessageBox.Show(
                actionName + " is not implemented yet.",
                "Solo · Family Renamer",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }
}

