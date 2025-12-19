using MeatFactoryWpfApp.DataAccess;
using MeatFactoryWpfApp.Infrastructure;
using MeatFactoryWpfApp.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Win32;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;

namespace MeatFactoryWpfApp.ViewModels
{
    public class MedicalsViewModel : ObservableObject
    {
        private readonly MedicalService _medicalService;
        private readonly OrderService _orderService;
        private readonly EmployeeService _employeeService;
        private readonly DatabaseService _lookupService;
        private readonly ExcelExportService _excelExportService;
        private readonly PdfExportService _pdfExportService;
        private readonly OrdersViewModel _ordersViewModel; // Добавлено

        private ObservableCollection<Medical> _allMedicals;
        private ICollectionView _filteredMedicals;
        private Medical _selectedMedical;
        private string _searchText;
        private ObservableCollection<Employee> _employeeFilters;
        private int? _selectedEmployeeFilter;
        private DateTime? _startDateFilter;
        private DateTime? _endDateFilter;

        public ICollectionView FilteredMedicals { get => _filteredMedicals; set => SetProperty(ref _filteredMedicals, value); }
        public Medical SelectedMedical { get => _selectedMedical; set { if (SetProperty(ref _selectedMedical, value)) RaiseCanExecuteChangedForAllCommands(); } }
        public string SearchText { get => _searchText; set { if (SetProperty(ref _searchText, value)) FilteredMedicals?.Refresh(); } }
        public ObservableCollection<Employee> EmployeeFilters { get => _employeeFilters; set => SetProperty(ref _employeeFilters, value); }
        public int? SelectedEmployeeFilter { get => _selectedEmployeeFilter; set { if (SetProperty(ref _selectedEmployeeFilter, value)) FilteredMedicals?.Refresh(); } }
        public DateTime? StartDateFilter { get => _startDateFilter; set { if (SetProperty(ref _startDateFilter, value)) FilteredMedicals?.Refresh(); } }
        public DateTime? EndDateFilter { get => _endDateFilter; set { if (SetProperty(ref _endDateFilter, value)) FilteredMedicals?.Refresh(); } }
        public ICommand AddCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand ClearFiltersCommand { get; }
        public ICommand ExportExcelCommand { get; }
        public ICommand ExportPdfCommand { get; }

        public MedicalsViewModel(MedicalService medicalService, OrderService orderService, EmployeeService employeeService, DatabaseService lookupService, ExcelExportService excelExportService, PdfExportService pdfExportService, OrdersViewModel ordersViewModel) // ИЗМЕНЕНО
        {
            _medicalService = medicalService;
            _orderService = orderService;
            _employeeService = employeeService;
            _lookupService = lookupService;
            _excelExportService = excelExportService;
            _pdfExportService = pdfExportService;
            _ordersViewModel = ordersViewModel;

            AddCommand = new RelayCommand(_ => AddMedical());
            EditCommand = new RelayCommand(_ => EditMedical(), _ => CanEditOrDeleteMedical());
            DeleteCommand = new RelayCommand(_ => DeleteMedical(), _ => CanEditOrDeleteMedical());
            ClearFiltersCommand = new RelayCommand(_ => ClearFilters());
            ExportExcelCommand = new RelayCommand(_ => ExportToExcel());
            ExportPdfCommand = new RelayCommand(_ => ExportToPdf());

            InitializeFilters();
            LoadMedicals();
        }

        private void InitializeFilters()
        {
            EmployeeFilters = new ObservableCollection<Employee>();
            EmployeeFilters.Add(new Employee { ID_Employee = 0, Name = "Все", Surname = "" });
            LoadFilterCollections();
            SelectedEmployeeFilter = 0;
            StartDateFilter = null;
            EndDateFilter = null;
        }

        private void LoadFilterCollections()
        {
            try
            {
                var employees = _employeeService.GetEmployeesWithDetails();
                foreach (var emp in employees) EmployeeFilters.Add(emp);
            }
            catch (Exception ex) { MessageBox.Show($"Ошибка загрузки данных для фильтров: {ex.Message}"); }
        }

        private void LoadMedicals()
        {
            try
            {
                _allMedicals = new ObservableCollection<Medical>(_medicalService.GetMedicalsWithDetails());
                FilteredMedicals = CollectionViewSource.GetDefaultView(_allMedicals);
                FilteredMedicals.Filter = FilterMedical;
                SelectedMedical = null;
            }
            catch (SqlException ex) { MessageBox.Show($"Ошибка БД при загрузке больничных: {ex.Message}"); }
            catch (Exception ex) { MessageBox.Show($"Ошибка при загрузке больничных: {ex.Message}"); }
        }

        private bool FilterMedical(object item)
        {
            if (!(item is Medical medical)) return false;
            bool searchTextMatch = true;
            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                string lowerSearch = SearchText.ToLower();
                searchTextMatch = (medical.EmployeeFullName?.ToLower().Contains(lowerSearch) ?? false) ||
                                  (medical.Document?.ToLower().Contains(lowerSearch) ?? false) ||
                                  (medical.OrderNumber?.ToLower().Contains(lowerSearch) ?? false);
            }
            bool employeeMatch = SelectedEmployeeFilter == 0 || GetEmployeeIdFromOrderId(medical.ID_Order) == SelectedEmployeeFilter;
            bool dateMatch = (!StartDateFilter.HasValue || medical.EndDate.Date >= StartDateFilter.Value.Date) &&
                             (!EndDateFilter.HasValue || medical.StartDate.Date <= EndDateFilter.Value.Date);

            return searchTextMatch && employeeMatch && dateMatch;
        }

        private int? GetEmployeeIdFromOrderId(int orderId)
        {
            try { return _orderService.GetOrderById(orderId)?.ID_Employee; } catch { return null; }
        }

        private void AddMedical()
        {
            var newMedical = new Medical { StartDate = DateTime.Today, EndDate = DateTime.Today.AddDays(7) };
            var editViewModel = new MedicalEditViewModel(newMedical, _medicalService, _orderService, _employeeService, _lookupService, true);
            var editWindow = new Views.MedicalEditWindow(editViewModel);
            if (editWindow.ShowDialog() == true) { LoadMedicals(); _ordersViewModel.LoadOrders(); }
        }

        private void EditMedical()
        {
            if (SelectedMedical == null) return;
            var medicalToEdit = _medicalService.GetMedicalById(SelectedMedical.ID_Medical);
            if (medicalToEdit == null) { MessageBox.Show("Не удалось загрузить данные."); return; }
            var editViewModel = new MedicalEditViewModel(medicalToEdit, _medicalService, _orderService, _employeeService, _lookupService, false);
            var editWindow = new Views.MedicalEditWindow(editViewModel);
            if (editWindow.ShowDialog() == true) { LoadMedicals(); _ordersViewModel.LoadOrders(); }
        }

        private void DeleteMedical()
        {
            if (SelectedMedical == null) return;
            if (MessageBox.Show($"Удалить запись о больничном для {SelectedMedical.EmployeeFullName}?\n\nВНИМАНИЕ: Это действие также удалит связанный приказ №{SelectedMedical.OrderNumber} и все записи, ссылающиеся на него!",
                                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    bool success = _orderService.DeleteOrderAndRelatedData(SelectedMedical.ID_Order);
                    if (success) { LoadMedicals(); _ordersViewModel.LoadOrders(); }
                    else { MessageBox.Show("Не удалось удалить связанный приказ."); }
                }
                catch (Exception ex) { MessageBox.Show($"Ошибка: {ex.Message}"); }
            }
        }

        private void ClearFilters()
        {
            SetProperty(ref _searchText, string.Empty, nameof(SearchText));
            SelectedEmployeeFilter = 0;
            StartDateFilter = null;
            EndDateFilter = null;
            FilteredMedicals?.Refresh();
        }

        private void ExportToExcel()
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Filter = "Excel файл (*.xlsx)|*.xlsx",
                Title = "Сохранить больничные как Excel",
                FileName = $"Больничные_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx"
            };
            if (saveFileDialog.ShowDialog() == true)
            {
                _excelExportService.ExportToExcel<Medical>(FilteredMedicals, "Больничные", saveFileDialog.FileName);
            }
        }

        private void ExportToPdf()
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Filter = "PDF файл (*.pdf)|*.pdf",
                Title = "Сохранить больничные как PDF",
                FileName = $"Больничные_{DateTime.Now:yyyyMMdd_HHmmss}.pdf"
            };
            if (saveFileDialog.ShowDialog() == true)
            {
                _pdfExportService.ExportMedicalsToPdf(FilteredMedicals, saveFileDialog.FileName);
            }
        }

        private bool CanEditOrDeleteMedical() => SelectedMedical != null;
        private void RaiseCanExecuteChangedForAllCommands()
        {
            (EditCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (DeleteCommand as RelayCommand)?.RaiseCanExecuteChanged();
        }
    }
}