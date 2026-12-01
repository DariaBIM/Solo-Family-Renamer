using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using RevitAPI_FamilyRenamerV02.R22.Models;
using RevitAPI_FamilyRenamerV02.R22.ViewModels;
using RevitAPI_FamilyRenamerV02.R22.Views;

namespace RevitAPI_FamilyRenamerV02.R22.MainView
{
    public partial class MainView : Window
    {
        private const string ReadOnlyNameTag = "ReadOnlyName";
        private const string EditableNameTag = "EditableName";

        private MainViewViewModel _viewModel;
        private TextBox _activeSelectableTextBox;

        public MainView()
        {
            InitializeComponent();
            DataContextChanged += OnDataContextChanged;
            PreviewMouseDown += MainView_PreviewMouseDown;
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (_viewModel != null)
            {
                _viewModel.RequestClose -= OnRequestClose;
            }

            _viewModel = DataContext as MainViewViewModel;
            if (_viewModel != null)
            {
                _viewModel.RequestClose += OnRequestClose;
            }
        }

        private void OnRequestClose(object sender, EventArgs e)
        {
            Close();
        }

        private void AboutButton_Click(object sender, RoutedEventArgs e)
        {
            MainViewViewModel viewModel = DataContext as MainViewViewModel;
            AboutWindow aboutWindow = new AboutWindow
            {
                Owner = this,
                RevitYear = viewModel == null ? string.Empty : viewModel.HostRevitVersion
            };
            aboutWindow.ShowDialog();
        }

        private void FamiliesExportModeButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFormatMenu(sender as Button);
        }

        private void FamiliesImportModeButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFormatMenu(sender as Button);
        }

        private void MappingExportModeButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFormatMenu(sender as Button);
        }

        private void MappingImportModeButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFormatMenu(sender as Button);
        }

        private static void OpenFormatMenu(Button button)
        {
            if (button == null || button.ContextMenu == null)
            {
                return;
            }

            button.ContextMenu.PlacementTarget = button;
            button.ContextMenu.DataContext = button.DataContext;
            button.ContextMenu.IsOpen = true;
        }

        private void FamiliesDataGrid_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            HandleDataGridPreviewKeyDown(FamiliesDataGrid, e, isMappingGrid: false);
        }

        private void MappingDataGrid_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            HandleDataGridPreviewKeyDown(MappingDataGrid, e, isMappingGrid: true);
        }

        private void HandleDataGridPreviewKeyDown(DataGrid dataGrid, KeyEventArgs e, bool isMappingGrid)
        {
            if (_viewModel == null || dataGrid == null)
            {
                return;
            }

            if (e.OriginalSource is TextBox)
            {
                return;
            }

            if (e.Key == Key.F2)
            {
                if (TryBeginEditOnCurrentCell(dataGrid))
                {
                    e.Handled = true;
                }

                return;
            }

            if (isMappingGrid)
            {
                if (e.Key == Key.C && Keyboard.Modifiers == ModifierKeys.Control)
                {
                    if (TryCopyMappingCells())
                    {
                        e.Handled = true;
                    }

                    return;
                }

                if (e.Key == Key.V && Keyboard.Modifiers == ModifierKeys.Control)
                {
                    if (TryPasteMappingCells())
                    {
                        e.Handled = true;
                    }

                    return;
                }
            }

            if (TryBeginEditOnCurrentCell(dataGrid, e))
            {
                e.Handled = true;
            }
        }

        private void MainView_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            CommitActiveEditableName();
        }

        private void SelectableNameTextBox_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            TextBox textBox = sender as TextBox;
            if (textBox == null)
            {
                return;
            }

            if (e.ChangedButton == MouseButton.Left && e.ClickCount >= 2)
            {
                e.Handled = true;
                ActivateSelectableTextBox(textBox, e);
                return;
            }

            if (textBox.Focusable)
            {
                return;
            }

            if (e.ClickCount == 1)
            {
                DeactivateActiveSelectableTextBox();
            }
        }

        private void SelectableNameTextBox_PreviewMouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            TextBox textBox = sender as TextBox;
            if (textBox == null)
            {
                return;
            }

            e.Handled = true;
            ActivateSelectableTextBox(textBox, e);
        }

        private void SelectableNameTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            TextBox textBox = sender as TextBox;
            if (textBox == null)
            {
                return;
            }

            if (e.Key == Key.C && Keyboard.Modifiers == ModifierKeys.Control)
            {
                CopyNameCellText(textBox.Text);
                e.Handled = true;
                return;
            }

            if (e.Key == Key.V && Keyboard.Modifiers == ModifierKeys.Control)
            {
                bool insertAtCaret = IsEditableNameTextBox(textBox) && !textBox.IsReadOnly;
                PasteIntoNewNameCell(textBox, insertAtCaret);
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Escape)
            {
                DeactivateSelectableTextBox(textBox);
                e.Handled = true;
                return;
            }

            if (e.Key == Key.F2 && IsEditableNameTextBox(textBox) && textBox.IsReadOnly)
            {
                BeginEditableNameTextBoxEdit(textBox);
                e.Handled = true;
            }
        }

        private void SelectableNameTextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            TextBox textBox = sender as TextBox;
            if (textBox == null)
            {
                return;
            }

            if (IsEditableNameTextBox(textBox))
            {
                UpdateTextBinding(textBox);
            }

            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (!ReferenceEquals(textBox, Keyboard.FocusedElement))
                {
                    DeactivateSelectableTextBox(textBox);
                }
            }));
        }

        private void ActivateSelectableTextBox(TextBox textBox, MouseButtonEventArgs e)
        {
            if (textBox == null)
            {
                return;
            }

            if (_activeSelectableTextBox != null && !ReferenceEquals(_activeSelectableTextBox, textBox))
            {
                DeactivateSelectableTextBox(_activeSelectableTextBox);
            }

            bool editable = IsEditableNameTextBox(textBox);
            textBox.Focusable = true;
            textBox.IsReadOnly = !editable;
            textBox.Focus();
            Keyboard.Focus(textBox);

            if (editable)
            {
                int caretIndex = GetCaretIndexFromClick(textBox, e);
                textBox.CaretIndex = caretIndex;
                textBox.SelectionLength = 0;
            }
            else
            {
                textBox.SelectAll();
            }

            _activeSelectableTextBox = textBox;
        }

        private void BeginEditableNameTextBoxEdit(TextBox textBox)
        {
            if (textBox == null || !IsEditableNameTextBox(textBox))
            {
                return;
            }

            if (_activeSelectableTextBox != null && !ReferenceEquals(_activeSelectableTextBox, textBox))
            {
                DeactivateSelectableTextBox(_activeSelectableTextBox);
            }

            textBox.Focusable = true;
            textBox.IsReadOnly = false;
            textBox.Focus();
            textBox.SelectAll();
            _activeSelectableTextBox = textBox;
        }

        private void DeactivateActiveSelectableTextBox()
        {
            if (_activeSelectableTextBox != null)
            {
                DeactivateSelectableTextBox(_activeSelectableTextBox);
            }
        }

        private void DeactivateSelectableTextBox(TextBox textBox)
        {
            if (textBox == null)
            {
                return;
            }

            if (IsEditableNameTextBox(textBox))
            {
                UpdateTextBinding(textBox);
            }

            textBox.IsReadOnly = true;
            textBox.Focusable = false;
            textBox.SelectionLength = 0;

            if (ReferenceEquals(_activeSelectableTextBox, textBox))
            {
                _activeSelectableTextBox = null;
            }
        }

        private bool TryBeginEditOnCurrentCell(DataGrid dataGrid)
        {
            return TryBeginEditOnCurrentCell(dataGrid, null);
        }

        private bool TryBeginEditOnCurrentCell(DataGrid dataGrid, KeyEventArgs keyEvent)
        {
            if (dataGrid == null || dataGrid.CurrentCell.Column == null)
            {
                return false;
            }

            string columnPath = GetColumnBindingPath(dataGrid.CurrentCell.Column);
            if (!IsEditableNameColumnPath(columnPath))
            {
                return false;
            }

            TextBox textBox = GetNameTextBoxFromCurrentCell(dataGrid);
            if (textBox == null)
            {
                return false;
            }

            BeginEditableNameTextBoxEdit(textBox);

            if (keyEvent != null && TryGetTextInput(keyEvent, out string inputText))
            {
                textBox.Text = inputText;
                textBox.CaretIndex = textBox.Text != null ? textBox.Text.Length : 0;
                textBox.SelectionLength = 0;
            }

            return true;
        }

        private static TextBox GetNameTextBoxFromCurrentCell(DataGrid dataGrid)
        {
            DataGridCell cell = GetDataGridCell(dataGrid, dataGrid.CurrentCell);
            if (cell == null)
            {
                return null;
            }

            return FindVisualChild<TextBox>(cell);
        }

        private static DataGridCell GetDataGridCell(DataGrid dataGrid, DataGridCellInfo cellInfo)
        {
            if (dataGrid == null || cellInfo.Item == null || cellInfo.Column == null)
            {
                return null;
            }

            DataGridRow row = dataGrid.ItemContainerGenerator.ContainerFromItem(cellInfo.Item) as DataGridRow;
            if (row == null)
            {
                return null;
            }

            int columnIndex = dataGrid.Columns.IndexOf(cellInfo.Column);
            if (columnIndex < 0)
            {
                return null;
            }

            DataGridCellsPresenter presenter = FindVisualChild<DataGridCellsPresenter>(row);
            if (presenter == null)
            {
                return null;
            }

            return presenter.ItemContainerGenerator.ContainerFromIndex(columnIndex) as DataGridCell;
        }

        private static T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            if (parent == null)
            {
                return null;
            }

            int childCount = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < childCount; i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(parent, i);
                T match = child as T;
                if (match != null)
                {
                    return match;
                }

                match = FindVisualChild<T>(child);
                if (match != null)
                {
                    return match;
                }
            }

            return null;
        }

        private static bool IsEditableNameTextBox(TextBox textBox)
        {
            return textBox != null
                && string.Equals(textBox.Tag as string, EditableNameTag, StringComparison.Ordinal);
        }

        private static bool IsEditableNameColumnPath(string path)
        {
            return path == nameof(FamilyRenameRow.NewFamilyName)
                || path == nameof(MappingRenameRow.NewFamilyName)
                || path == nameof(MappingRenameRow.NewTypeName);
        }

        private static bool TryGetTextInput(KeyEventArgs e, out string text)
        {
            text = null;
            if (e == null)
            {
                return false;
            }

            if (Keyboard.Modifiers != ModifierKeys.None && Keyboard.Modifiers != ModifierKeys.Shift)
            {
                return false;
            }

            if (e.Key == Key.Space)
            {
                text = " ";
                return true;
            }

            if (e.Key >= Key.A && e.Key <= Key.Z)
            {
                bool isShift = (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;
                char letter = (char)('a' + (e.Key - Key.A));
                text = isShift ? char.ToUpperInvariant(letter).ToString() : letter.ToString();
                return true;
            }

            if (e.Key >= Key.D0 && e.Key <= Key.D9)
            {
                bool isShift = (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;
                string digits = ")!@#$%^&*(";
                char digit = (char)('0' + (e.Key - Key.D0));
                text = isShift ? digits[e.Key - Key.D0].ToString() : digit.ToString();
                return true;
            }

            if (e.Key >= Key.NumPad0 && e.Key <= Key.NumPad9)
            {
                text = ((char)('0' + (e.Key - Key.NumPad0))).ToString();
                return true;
            }

            return false;
        }

        private bool TryCopyMappingCells()
        {
            string columnPath = GetCurrentColumnBindingPath();
            if (string.IsNullOrEmpty(columnPath) || !IsCopyableColumnPath(columnPath))
            {
                return false;
            }

            List<MappingRenameRow> visibleRows = GetVisibleMappingRows();
            List<MappingRenameRow> rowsToCopy = GetRowsForCopy(visibleRows);
            if (rowsToCopy.Count == 0)
            {
                return false;
            }

            var values = new List<string>();
            foreach (MappingRenameRow row in rowsToCopy)
            {
                values.Add(GetMappingCellText(row, columnPath));
            }

            string clipboardText = values.Count == 1
                ? values[0]
                : string.Join(Environment.NewLine, values);

            try
            {
                Clipboard.SetText(clipboardText);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private bool TryPasteMappingCells()
        {
            DataGridCellInfo currentCell = MappingDataGrid.CurrentCell;
            if (currentCell.Item == null || currentCell.Column == null)
            {
                return false;
            }

            string startColumnPath = GetColumnBindingPath(currentCell.Column);
            if (!IsEditableColumnPath(startColumnPath))
            {
                return false;
            }

            string clipboardText;
            try
            {
                clipboardText = Clipboard.GetText();
            }
            catch
            {
                return false;
            }

            if (clipboardText == null)
            {
                return false;
            }

            List<MappingRenameRow> visibleRows = GetVisibleMappingRows();
            MappingRenameRow startRow = currentCell.Item as MappingRenameRow;
            if (startRow == null)
            {
                return false;
            }

            int startRowIndex = visibleRows.IndexOf(startRow);
            if (startRowIndex < 0)
            {
                return false;
            }

            int startColumnIndex = MappingDataGrid.Columns.IndexOf(currentCell.Column);
            if (startColumnIndex < 0)
            {
                return false;
            }

            string[] lines = clipboardText
                .Replace("\r\n", "\n")
                .Replace('\r', '\n')
                .Split(new[] { '\n' }, StringSplitOptions.None);

            bool pasted = false;
            for (int lineIndex = 0; lineIndex < lines.Length; lineIndex++)
            {
                int targetRowIndex = startRowIndex + lineIndex;
                if (targetRowIndex >= visibleRows.Count)
                {
                    break;
                }

                MappingRenameRow targetRow = visibleRows[targetRowIndex];
                string[] cells = lines[lineIndex].Split('\t');
                for (int cellIndex = 0; cellIndex < cells.Length; cellIndex++)
                {
                    int targetColumnIndex = startColumnIndex + cellIndex;
                    if (targetColumnIndex >= MappingDataGrid.Columns.Count)
                    {
                        break;
                    }

                    string targetPath = GetColumnBindingPath(MappingDataGrid.Columns[targetColumnIndex]);
                    if (!IsEditableColumnPath(targetPath))
                    {
                        continue;
                    }

                    SetMappingCellText(targetRow, targetPath, cells[cellIndex]);
                    pasted = true;
                }
            }

            if (pasted)
            {
                _viewModel.OnMappingClipboardOperationCompleted();
            }

            return pasted;
        }

        private List<MappingRenameRow> GetRowsForCopy(List<MappingRenameRow> visibleRows)
        {
            if (MappingDataGrid.SelectedItems != null && MappingDataGrid.SelectedItems.Count > 1)
            {
                var selectedRows = new List<MappingRenameRow>();
                foreach (object item in MappingDataGrid.SelectedItems)
                {
                    MappingRenameRow row = item as MappingRenameRow;
                    if (row != null && visibleRows.Contains(row))
                    {
                        selectedRows.Add(row);
                    }
                }

                return selectedRows
                    .OrderBy(row => visibleRows.IndexOf(row))
                    .ToList();
            }

            MappingRenameRow currentRow = MappingDataGrid.CurrentCell.Item as MappingRenameRow;
            if (currentRow != null && visibleRows.Contains(currentRow))
            {
                return new List<MappingRenameRow> { currentRow };
            }

            return new List<MappingRenameRow>();
        }

        private List<MappingRenameRow> GetVisibleMappingRows()
        {
            return _viewModel.MappingRowsView.Cast<MappingRenameRow>().ToList();
        }

        private string GetCurrentColumnBindingPath()
        {
            if (MappingDataGrid.CurrentCell.Column == null)
            {
                return null;
            }

            return GetColumnBindingPath(MappingDataGrid.CurrentCell.Column);
        }

        private static string GetColumnBindingPath(DataGridColumn column)
        {
            if (!string.IsNullOrWhiteSpace(column.SortMemberPath))
            {
                return column.SortMemberPath;
            }

            DataGridBoundColumn boundColumn = column as DataGridBoundColumn;
            if (boundColumn == null)
            {
                return null;
            }

            Binding binding = boundColumn.Binding as Binding;
            if (binding == null || binding.Path == null)
            {
                return null;
            }

            return binding.Path.Path;
        }

        private static bool IsCopyableColumnPath(string path)
        {
            return path == nameof(MappingRenameRow.CountInModel)
                || path == nameof(MappingRenameRow.CategoryName)
                || path == nameof(MappingRenameRow.FamilyName)
                || path == nameof(MappingRenameRow.TypeName)
                || path == nameof(MappingRenameRow.NewFamilyName)
                || path == nameof(MappingRenameRow.NewTypeName)
                || path == nameof(MappingRenameRow.Status);
        }

        private static bool IsEditableColumnPath(string path)
        {
            return path == nameof(MappingRenameRow.NewFamilyName)
                || path == nameof(MappingRenameRow.NewTypeName);
        }

        private static string GetMappingCellText(MappingRenameRow row, string path)
        {
            if (row == null)
            {
                return string.Empty;
            }

            if (path == nameof(MappingRenameRow.CountInModel))
            {
                return row.CountInModel.ToString();
            }

            if (path == nameof(MappingRenameRow.CategoryName))
            {
                return row.CategoryName ?? string.Empty;
            }

            if (path == nameof(MappingRenameRow.FamilyName))
            {
                return row.FamilyName ?? string.Empty;
            }

            if (path == nameof(MappingRenameRow.TypeName))
            {
                return row.TypeName ?? string.Empty;
            }

            if (path == nameof(MappingRenameRow.NewFamilyName))
            {
                return row.NewFamilyName ?? string.Empty;
            }

            if (path == nameof(MappingRenameRow.NewTypeName))
            {
                return row.NewTypeName ?? string.Empty;
            }

            if (path == nameof(MappingRenameRow.Status))
            {
                return row.Status ?? string.Empty;
            }

            return string.Empty;
        }

        private static void SetMappingCellText(MappingRenameRow row, string path, string value)
        {
            if (row == null)
            {
                return;
            }

            if (path == nameof(MappingRenameRow.NewFamilyName))
            {
                row.NewFamilyName = value ?? string.Empty;
            }
            else if (path == nameof(MappingRenameRow.NewTypeName))
            {
                row.NewTypeName = value ?? string.Empty;
            }
        }

        private void NameCellGrid_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            TextBox textBox = FindClickedNameTextBox(e.OriginalSource as DependencyObject);
            if (textBox == null)
            {
                return;
            }

            e.Handled = true;
            ShowNameCellContextMenu(textBox);
        }

        private void ShowNameCellContextMenu(TextBox textBox)
        {
            string capturedText = textBox.Text ?? string.Empty;
            bool editable = IsEditableNameTextBox(textBox);
            DataGrid grid = FindVisualParent<DataGrid>(textBox);
            DataGridRow row = FindVisualParent<DataGridRow>(textBox);
            object rowItem = row != null ? row.Item : null;
            string columnPath = GetTextBoxColumnPath(textBox);
            string targetPath = GetNewNameTargetPath(columnPath);

            ContextMenu menu = new ContextMenu();
            menu.Items.Add(CreateNameMenuItem("Copy", delegate { CopyNameCellText(capturedText); }));
            if (editable)
            {
                menu.Items.Add(CreateNameMenuItem("Paste", delegate
                {
                    PasteClipboardIntoRow(grid, rowItem, targetPath, null, false);
                }));
            }

            menu.Items.Add(CreateNameMenuItem("Select All", delegate
            {
                SelectAllNameCell(grid, rowItem, columnPath, editable);
            }));
            menu.PlacementTarget = textBox;
            menu.Placement = PlacementMode.MousePoint;
            textBox.ContextMenu = menu;
            menu.IsOpen = true;
        }

        private static MenuItem CreateNameMenuItem(string header, Action action)
        {
            MenuItem item = new MenuItem();
            item.Header = header;
            item.Click += delegate { action(); };
            return item;
        }

        private void CommitActiveEditableName()
        {
            if (_activeSelectableTextBox == null || !IsEditableNameTextBox(_activeSelectableTextBox))
            {
                return;
            }

            UpdateTextBinding(_activeSelectableTextBox);
        }

        private void PasteIntoNewNameCell(TextBox origin, bool insertAtCaret)
        {
            if (origin == null)
            {
                return;
            }

            DataGrid grid = FindVisualParent<DataGrid>(origin);
            DataGridRow row = FindVisualParent<DataGridRow>(origin);
            object rowItem = row != null ? row.Item : null;
            string targetPath = GetNewNameTargetPath(GetTextBoxColumnPath(origin));
            TextBox editBox = insertAtCaret ? origin : null;
            PasteClipboardIntoRow(grid, rowItem, targetPath, editBox, insertAtCaret);
        }

        private void PasteClipboardIntoRow(DataGrid grid, object rowItem, string targetPath, TextBox editBox, bool insertAtCaret)
        {
            string clipboard = ReadClipboardText();
            if (clipboard == null || rowItem == null || string.IsNullOrEmpty(targetPath))
            {
                return;
            }

            clipboard = FirstLine(clipboard);
            string newValue = clipboard;
            int caret = clipboard.Length;
            if (insertAtCaret && editBox != null)
            {
                string current = editBox.Text ?? string.Empty;
                int start = editBox.SelectionStart;
                if (start < 0)
                {
                    start = 0;
                }

                if (start > current.Length)
                {
                    start = current.Length;
                }

                int length = editBox.SelectionLength;
                if (length < 0)
                {
                    length = 0;
                }

                if (start + length > current.Length)
                {
                    length = current.Length - start;
                }

                newValue = current.Remove(start, length).Insert(start, clipboard);
                caret = start + clipboard.Length;
            }

            AssignNewName(rowItem, targetPath, newValue);
            TextBox target = editBox;
            if (target == null)
            {
                target = FindNameTextBox(grid, rowItem, targetPath);
            }

            if (target == null)
            {
                return;
            }

            BeginEditableNameTextBoxEdit(target);
            int textLength = target.Text != null ? target.Text.Length : 0;
            if (caret < 0)
            {
                caret = 0;
            }

            if (caret > textLength)
            {
                caret = textLength;
            }

            target.CaretIndex = caret;
            target.SelectionLength = 0;
        }

        private void SelectAllNameCell(DataGrid grid, object rowItem, string columnPath, bool editable)
        {
            TextBox textBox = FindNameTextBox(grid, rowItem, columnPath);
            if (textBox == null)
            {
                return;
            }

            if (editable)
            {
                BeginEditableNameTextBoxEdit(textBox);
                return;
            }

            if (_activeSelectableTextBox != null && !ReferenceEquals(_activeSelectableTextBox, textBox))
            {
                DeactivateSelectableTextBox(_activeSelectableTextBox);
            }

            textBox.Focusable = true;
            textBox.IsReadOnly = true;
            textBox.Focus();
            Keyboard.Focus(textBox);
            textBox.SelectAll();
            _activeSelectableTextBox = textBox;
        }

        private static void CopyNameCellText(string text)
        {
            string value = text ?? string.Empty;
            try
            {
                DataObject data = new DataObject();
                data.SetData(DataFormats.UnicodeText, value);
                data.SetData(DataFormats.Text, value);
                Clipboard.SetDataObject(data, true);
            }
            catch
            {
            }
        }

        private static string ReadClipboardText()
        {
            try
            {
                if (!Clipboard.ContainsText())
                {
                    return null;
                }

                return Clipboard.GetText();
            }
            catch
            {
                return null;
            }
        }

        private static string FirstLine(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            int index = text.IndexOfAny(new[] { '\r', '\n' });
            if (index < 0)
            {
                return text;
            }

            return text.Substring(0, index);
        }

        private static void AssignNewName(object item, string targetPath, string value)
        {
            string text = value ?? string.Empty;
            FamilyRenameRow family = item as FamilyRenameRow;
            if (family != null)
            {
                family.NewFamilyName = text;
                return;
            }

            MappingRenameRow mapping = item as MappingRenameRow;
            if (mapping == null)
            {
                return;
            }

            if (targetPath == nameof(MappingRenameRow.NewTypeName))
            {
                mapping.NewTypeName = text;
            }
            else
            {
                mapping.NewFamilyName = text;
            }
        }

        private static void UpdateTextBinding(TextBox textBox)
        {
            if (textBox == null)
            {
                return;
            }

            BindingExpression expression = textBox.GetBindingExpression(TextBox.TextProperty);
            if (expression != null)
            {
                expression.UpdateSource();
            }
        }

        private static int GetCaretIndexFromClick(TextBox textBox, MouseButtonEventArgs e)
        {
            string text = textBox.Text ?? string.Empty;
            if (e == null || text.Length == 0)
            {
                return 0;
            }

            Point position = e.GetPosition(textBox);
            int caretIndex;
            try
            {
                caretIndex = textBox.GetCharacterIndexFromPoint(position, false);
            }
            catch (InvalidOperationException)
            {
                return text.Length;
            }

            if (caretIndex < 0)
            {
                return text.Length;
            }

            try
            {
                Rect characterRect = textBox.GetRectFromCharacterIndex(caretIndex);
                if (position.X > characterRect.Right)
                {
                    caretIndex++;
                }
            }
            catch (InvalidOperationException)
            {
            }

            if (caretIndex < 0)
            {
                return 0;
            }

            if (caretIndex > text.Length)
            {
                return text.Length;
            }

            return caretIndex;
        }

        private static string GetNewNameTargetPath(string columnPath)
        {
            if (string.IsNullOrEmpty(columnPath))
            {
                return null;
            }

            if (columnPath == nameof(MappingRenameRow.TypeName)
                || columnPath == nameof(MappingRenameRow.NewTypeName))
            {
                return nameof(MappingRenameRow.NewTypeName);
            }

            return nameof(FamilyRenameRow.NewFamilyName);
        }

        private static string GetTextBoxColumnPath(TextBox textBox)
        {
            DataGridCell cell = FindVisualParent<DataGridCell>(textBox);
            if (cell == null || cell.Column == null)
            {
                return null;
            }

            return GetColumnBindingPath(cell.Column);
        }

        private static bool IsNameColumnPath(string path)
        {
            return path == nameof(FamilyRenameRow.FamilyName)
                || path == nameof(FamilyRenameRow.NewFamilyName)
                || path == nameof(MappingRenameRow.FamilyName)
                || path == nameof(MappingRenameRow.TypeName)
                || path == nameof(MappingRenameRow.NewFamilyName)
                || path == nameof(MappingRenameRow.NewTypeName);
        }

        private static bool IsReadOnlyNameTextBox(TextBox textBox)
        {
            return textBox != null
                && string.Equals(textBox.Tag as string, ReadOnlyNameTag, StringComparison.Ordinal);
        }

        private TextBox FindNameTextBox(DataGrid grid, object rowItem, string columnPath)
        {
            if (grid == null || rowItem == null || string.IsNullOrEmpty(columnPath))
            {
                return null;
            }

            DataGridColumn column = null;
            foreach (DataGridColumn candidate in grid.Columns)
            {
                if (GetColumnBindingPath(candidate) == columnPath)
                {
                    column = candidate;
                    break;
                }
            }

            if (column == null)
            {
                return null;
            }

            grid.ScrollIntoView(rowItem, column);
            grid.UpdateLayout();
            DataGridCell cell = GetDataGridCell(grid, new DataGridCellInfo(rowItem, column));
            if (cell == null)
            {
                return null;
            }

            return FindVisualChild<TextBox>(cell);
        }

        private static TextBox FindClickedNameTextBox(DependencyObject source)
        {
            TextBox textBox = FindNameTextBoxAncestor(source);
            if (textBox != null)
            {
                return textBox;
            }

            DataGridCell cell = FindVisualParent<DataGridCell>(source);
            if (cell == null || cell.Column == null || !IsNameColumnPath(GetColumnBindingPath(cell.Column)))
            {
                return null;
            }

            return FindVisualChild<TextBox>(cell);
        }

        private static TextBox FindNameTextBoxAncestor(DependencyObject source)
        {
            DependencyObject current = source;
            while (current != null)
            {
                TextBox textBox = current as TextBox;
                if (IsEditableNameTextBox(textBox) || IsReadOnlyNameTextBox(textBox))
                {
                    return textBox;
                }

                current = GetParentObject(current);
            }

            return null;
        }

        private static T FindVisualParent<T>(DependencyObject child) where T : DependencyObject
        {
            DependencyObject current = child;
            while (current != null)
            {
                T match = current as T;
                if (match != null)
                {
                    return match;
                }

                current = GetParentObject(current);
            }

            return null;
        }

        private static DependencyObject GetParentObject(DependencyObject child)
        {
            if (child == null)
            {
                return null;
            }

            Visual visual = child as Visual;
            if (visual != null)
            {
                return VisualTreeHelper.GetParent(visual);
            }

            ContentElement content = child as ContentElement;
            if (content != null)
            {
                return ContentOperations.GetParent(content);
            }

            return LogicalTreeHelper.GetParent(child);
        }
    }
}
