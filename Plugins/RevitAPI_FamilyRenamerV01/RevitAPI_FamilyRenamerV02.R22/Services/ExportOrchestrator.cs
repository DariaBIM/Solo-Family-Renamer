using System;
using System.Windows;
using Microsoft.Win32;
using ZimovetsPluginLibrary.Parameters.Export.Models;
using ZimovetsPluginLibrary.Parameters.Export.Options;

namespace RevitAPI_FamilyRenamerV02.R22.Services
{
    public class ExportOrchestrator
    {
        private const string DialogTitle = "Solo · Family Renamer";

        private readonly ZimovetsPluginLibrary.Parameters.Export.Services.CsvExportService _csvExportService;
        private readonly ZimovetsPluginLibrary.Parameters.Export.Services.ExcelExportService _excelExportService;
        private readonly ZimovetsPluginLibrary.Parameters.Export.Services.GoogleSheetsExportService _googleSheetsExportService;

        public ExportOrchestrator()
        {
            _csvExportService = new ZimovetsPluginLibrary.Parameters.Export.Services.CsvExportService();
            _excelExportService = new ZimovetsPluginLibrary.Parameters.Export.Services.ExcelExportService();
            _googleSheetsExportService = new ZimovetsPluginLibrary.Parameters.Export.Services.GoogleSheetsExportService();
        }

        public void ExportCsv(ExportTable table, string defaultFileName, string successMessage)
        {
            string filePath;
            if (!TryPrepareFileExport(table, "CSV files (*.csv)|*.csv", defaultFileName, out filePath))
            {
                return;
            }

            CsvExportOptions options = CsvExportPresets.GoogleSheets();

            try
            {
                _csvExportService.Export(table, filePath, options);
                ShowSuccess(successMessage);
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        public void ExportExcel(ExportTable table, string defaultFileName, string sheetName, string successMessage)
        {
            string filePath;
            if (!TryPrepareFileExport(table, "Excel Workbook (*.xlsx)|*.xlsx", defaultFileName, out filePath))
            {
                return;
            }

            ExcelExportOptions options = new ExcelExportOptions
            {
                SheetName = sheetName,
                UseAutoFilter = true,
                FreezeTopRow = true,
                AdjustColumnsToContents = true,
                StyleHeader = true,
                TextColumnKeys = new System.Collections.Generic.List<string>
                {
                    "FamilyName",
                    "NewFamilyName",
                    "TypeName",
                    "NewTypeName"
                }
            };

            try
            {
                _excelExportService.Export(table, filePath, options);
                ShowSuccess(successMessage);
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private static bool TryPrepareFileExport(ExportTable table, string filter, string defaultFileName, out string filePath)
        {
            filePath = null;

            if (!ValidateExportTable(table))
            {
                return false;
            }

            SaveFileDialog dialog = new SaveFileDialog
            {
                Filter = filter,
                FileName = defaultFileName
            };

            bool? dialogResult = dialog.ShowDialog();
            if (dialogResult != true)
            {
                return false;
            }

            filePath = dialog.FileName;
            return true;
        }

        private static bool ValidateExportTable(ExportTable table)
        {
            if (table == null)
            {
                MessageBox.Show(
                    "Nothing to export.",
                    DialogTitle,
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return false;
            }

            return true;
        }

        private static void ShowSuccess(string message)
        {
            MessageBox.Show(
                message,
                DialogTitle,
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        private static void ShowError(string message)
        {
            MessageBox.Show(
                message,
                DialogTitle,
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}

