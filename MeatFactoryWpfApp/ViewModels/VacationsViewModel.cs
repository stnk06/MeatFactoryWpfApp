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
    public class VacationsViewModel : ObservableObject
    {
        private readonly VacationService _vacationService;
        private readonly OrderService _orderService;
        private readonly EmployeeService _employeeService;
        private readonly DatabaseService _lookupService;
        private readonly ExcelExportService _excelExportService;
        private readonly PdfExportService _pdfExportService;
        private readonly OrdersViewModel _ordersViewModel; // Добавлено поле

        private ObservableCollection<Vacation> _allVacations;
        private ICollectionView _filteredVacations;
        private Vacation _selectedVacation;
        private string _searchText;
        private ObservableCollection<Employee> _employeeFilters;
        private int? _selectedEmployeeFilter;
        private ObservableCollection<TypeVacation> _typeVacationFilters;
        private int? _selectedTypeVacationFilter;
        private DateTime? _startDateFilter;
        private DateTime? _endDateFilter;


        public ICollectionView FilteredVacations { get => _filteredVacations; set => SetProperty(ref _filteredVacations, value); }
        public Vacation SelectedVacation { get => _selectedVacation; set { if (SetProperty(ref _selectedVacation, value)) RaiseCanExecuteChangedForAllCommands(); } }
        public string SearchText { get => _searchText; set { if (SetProperty(ref _searchText, value)) FilteredVacations?.Refresh(); } }
        public ObservableCollection<Employee> EmployeeFilters { get => _employeeFilters; set => SetProperty(ref _employeeFilters, value); }
        public int? SelectedEmployeeFilter { get => _selectedEmployeeFilter; set { if (SetProperty(ref _selectedEmployeeFilter, value)) FilteredVacations?.Refresh(); } }
        public ObservableCollection<TypeVacation> TypeVacationFilters { get => _typeVacationFilters; set => SetProperty(ref _typeVacationFilters, value); }
        public int? SelectedTypeVacationFilter { get => _selectedTypeVacationFilter; set { if (SetProperty(ref _selectedTypeVacationFilter, value)) FilteredVacations?.Refresh(); } }
        public DateTime? StartDateFilter { get => _startDateFilter; set { if (SetProperty(ref _startDateFilter, value)) FilteredVacations?.Refresh(); } }
        public DateTime? EndDateFilter { get => _endDateFilter; set { if (SetProperty(ref _endDateFilter, value)) FilteredVacations?.Refresh(); } }

        public ICommand AddCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand ClearFiltersCommand { get; }
        public ICommand ExportExcelCommand { get; }
        public ICommand ExportPdfCommand { get; }

        public VacationsViewModel(VacationService vacationService, OrderService orderService, EmployeeService employeeService, DatabaseService lookupService, ExcelExportService excelExportService, PdfExportService pdfExportService, OrdersViewModel ordersViewModel)
        {
            _vacationService = vacationService;
            _orderService = orderService;
            _employeeService = employeeService;
            _lookupService = lookupService;
            _excelExportService = excelExportService;
            _pdfExportService = pdfExportService;
            _ordersViewModel = ordersViewModel; // Инициализация

            AddCommand = new RelayCommand(_ => AddVacation());
            EditCommand = new RelayCommand(_ => EditVacation(), _ => CanEditOrDeleteVacation());
            DeleteCommand = new RelayCommand(_ => DeleteVacation(), _ => CanEditOrDeleteVacation());
            ClearFiltersCommand = new RelayCommand(_ => ClearFilters());
            ExportExcelCommand = new RelayCommand(_ => ExportToExcel());
            ExportPdfCommand = new RelayCommand(_ => ExportToPdf());

            InitializeFilters();
            LoadVacations();
        }

        private void InitializeFilters()
        {
            EmployeeFilters = new ObservableCollection<Employee>();
            TypeVacationFilters = new ObservableCollection<TypeVacation>();
            EmployeeFilters.Add(new Employee { ID_Employee = 0, Name = "Все", Surname = "" });
            TypeVacationFilters.Add(new TypeVacation { ID_TypeVacation = 0, TypeVacationName = "Все" });
            LoadFilterCollections();
            SelectedEmployeeFilter = 0;
            SelectedTypeVacationFilter = 0;
            StartDateFilter = null;
            EndDateFilter = null;
        }

        private void LoadFilterCollections()
        {
            try
            {
                var employees = _employeeService.GetEmployeesWithDetails();
                foreach (var emp in employees) EmployeeFilters.Add(emp);
                var types = _lookupService.GetTypeVacations();
                foreach (var type in types) TypeVacationFilters.Add(type);
            }
            catch (Exception ex) { MessageBox.Show($"Ошибка загрузки фильтров: {ex.Message}"); }
        }

        private void LoadVacations()
        {
            try
            {
                _allVacations = new ObservableCollection<Vacation>(_vacationService.GetVacationsWithDetails());
                FilteredVacations = CollectionViewSource.GetDefaultView(_allVacations);
                FilteredVacations.Filter = FilterVacation;
                SelectedVacation = null;
            }
            catch (SqlException ex) { MessageBox.Show($"Ошибка БД при загрузке отпусков: {ex.Message}"); }
            catch (Exception ex) { MessageBox.Show($"Ошибка при загрузке отпусков: {ex.Message}"); }
        }

        private bool FilterVacation(object item)
        {
            if (!(item is Vacation vacation)) return false;

            bool searchTextMatch = true;
            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                string lowerSearch = SearchText.ToLower();
                searchTextMatch = (vacation.EmployeeFullName?.ToLower().Contains(lowerSearch) ?? false) ||
                                  (vacation.TypeVacationName?.ToLower().Contains(lowerSearch) ?? false) ||
                                  (vacation.OrderNumber?.ToLower().Contains(lowerSearch) ?? false);
            }

            bool employeeMatch = (SelectedEmployeeFilter == 0) || GetEmployeeIdFromOrderId(vacation.ID_Order) == SelectedEmployeeFilter;
            bool typeMatch = (SelectedTypeVacationFilter == 0) || (vacation.ID_TypeVacation == SelectedTypeVacationFilter);
            bool dateMatch = (!StartDateFilter.HasValue || vacation.EndDate.Date >= StartDateFilter.Value.Date) &&
                             (!EndDateFilter.HasValue || vacation.StartDate.Date <= EndDateFilter.Value.Date);


            return searchTextMatch && employeeMatch && typeMatch && dateMatch;
        }

        private int? GetEmployeeIdFromOrderId(int orderId)
        {
            try { return _orderService.GetOrderById(orderId)?.ID_Employee; } catch { return null; }
        }

        private void AddVacation()
        {
            var newVacation = new Vacation { StartDate = DateTime.Today, EndDate = DateTime.Today.AddDays(14) };
            var editViewModel = new VacationEditViewModel(newVacation, _vacationService, _orderService, _employeeService, _lookupService, true);
            var editWindow = new Views.VacationEditWindow(editViewModel);
            if (editWindow.ShowDialog() == true) { LoadVacations(); _ordersViewModel.LoadOrders(); }
        }

        private void EditVacation()
        {
            if (SelectedVacation == null) return;
            var vacationToEdit = _vacationService.GetVacationById(SelectedVacation.ID_Vacation);
            if (vacationToEdit == null) { MessageBox.Show("Не удалось загрузить данные."); return; }
            var editViewModel = new VacationEditViewModel(vacationToEdit, _vacationService, _orderService, _employeeService, _lookupService, false);
            var editWindow = new Views.VacationEditWindow(editViewModel);
            if (editWindow.ShowDialog() == true) { LoadVacations(); _ordersViewModel.LoadOrders(); }
        }

        private void DeleteVacation()
        {
            if (SelectedVacation == null) return;
            if (MessageBox.Show($"Удалить запись об отпуске {SelectedVacation.EmployeeFullName}?\n\nВНИМАНИЕ: Это действие также удалит связанный приказ №{SelectedVacation.OrderNumber} и все записи, ссылающиеся на него!",
                                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    bool success = _orderService.DeleteOrderAndRelatedData(SelectedVacation.ID_Order);
                    if (success) { LoadVacations(); _ordersViewModel.LoadOrders(); }
                    else { MessageBox.Show("Не удалось удалить связанный приказ."); }
                }
                catch (Exception ex) { MessageBox.Show($"Ошибка: {ex.Message}"); }
            }
        }

        private void ClearFilters()
        {
            SetProperty(ref _searchText, string.Empty, nameof(SearchText));
            SelectedEmployeeFilter = 0;
            SelectedTypeVacationFilter = 0;
            StartDateFilter = null;
            EndDateFilter = null;
            FilteredVacations?.Refresh();
        }
        private void ExportToExcel()
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Filter = "Excel файл (*.xlsx)|*.xlsx",
                Title = "Сохранить отпуска как Excel",
                FileName = $"Отпуска_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx"
            };
            if (saveFileDialog.ShowDialog() == true)
            {
                _excelExportService.ExportToExcel<Vacation>(FilteredVacations, "Отпуска", saveFileDialog.FileName);
            }
        }

        private void ExportToPdf()
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Filter = "PDF файл (*.pdf)|*.pdf",
                Title = "Сохранить отпуска как PDF",
                FileName = $"Отпуска_{DateTime.Now:yyyyMMdd_HHmmss}.pdf"
            };
            if (saveFileDialog.ShowDialog() == true)
            {
                _pdfExportService.ExportVacationsToPdf(FilteredVacations, saveFileDialog.FileName);
            }
        }


        private bool CanEditOrDeleteVacation() => SelectedVacation != null;
        private void RaiseCanExecuteChangedForAllCommands()
        {
            (EditCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (DeleteCommand as RelayCommand)?.RaiseCanExecuteChanged();
        }
    }
}