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
    public class EmploymentsViewModel : ObservableObject
    {
        private readonly EmploymentService _employmentService;
        private readonly EmployeeService _employeeService;
        private readonly DatabaseService _lookupService;
        private readonly OrderService _orderService;
        private readonly ExcelExportService _excelExportService;
        private readonly OrdersViewModel _ordersViewModel; // Добавлено

        private ObservableCollection<Employment> _allEmployments;
        private ICollectionView _filteredEmployments;
        private Employment _selectedEmployment;
        private string _searchText;
        private ObservableCollection<Employee> _employeeFilters;
        private int? _selectedEmployeeFilter;
        private ObservableCollection<Department> _departmentFilters;
        private int? _selectedDepartmentFilter;
        private ObservableCollection<Position> _positionFilters;
        private int? _selectedPositionFilter;
        private DateTime? _startDateFilter;
        private DateTime? _endDateFilter;

        public ICollectionView FilteredEmployments { get => _filteredEmployments; set => SetProperty(ref _filteredEmployments, value); }
        public Employment SelectedEmployment { get => _selectedEmployment; set { if (SetProperty(ref _selectedEmployment, value)) RaiseCanExecuteChangedForAllCommands(); } }
        public string SearchText { get => _searchText; set { if (SetProperty(ref _searchText, value)) FilteredEmployments?.Refresh(); } }
        public ObservableCollection<Employee> EmployeeFilters { get => _employeeFilters; set => SetProperty(ref _employeeFilters, value); }
        public int? SelectedEmployeeFilter { get => _selectedEmployeeFilter; set { if (SetProperty(ref _selectedEmployeeFilter, value)) FilteredEmployments?.Refresh(); } }
        public ObservableCollection<Department> DepartmentFilters { get => _departmentFilters; set => SetProperty(ref _departmentFilters, value); }
        public int? SelectedDepartmentFilter { get => _selectedDepartmentFilter; set { if (SetProperty(ref _selectedDepartmentFilter, value)) FilteredEmployments?.Refresh(); } }
        public ObservableCollection<Position> PositionFilters { get => _positionFilters; set => SetProperty(ref _positionFilters, value); }
        public int? SelectedPositionFilter { get => _selectedPositionFilter; set { if (SetProperty(ref _selectedPositionFilter, value)) FilteredEmployments?.Refresh(); } }
        public DateTime? StartDateFilter { get => _startDateFilter; set { if (SetProperty(ref _startDateFilter, value)) FilteredEmployments?.Refresh(); } }
        public DateTime? EndDateFilter { get => _endDateFilter; set { if (SetProperty(ref _endDateFilter, value)) FilteredEmployments?.Refresh(); } }

        public ICommand AddCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand ClearFiltersCommand { get; }
        public ICommand ExportExcelCommand { get; }

        public EmploymentsViewModel(EmploymentService employmentService, EmployeeService employeeService, DatabaseService lookupService, OrderService orderService, ExcelExportService excelExportService, OrdersViewModel ordersViewModel) // ИЗМЕНЕНО
        {
            _employmentService = employmentService;
            _employeeService = employeeService;
            _lookupService = lookupService;
            _orderService = orderService;
            _excelExportService = excelExportService;
            _ordersViewModel = ordersViewModel;

            AddCommand = new RelayCommand(_ => AddEmployment());
            EditCommand = new RelayCommand(_ => EditEmployment(), _ => CanEditOrDeleteEmployment());
            DeleteCommand = new RelayCommand(_ => DeleteEmployment(), _ => CanEditOrDeleteEmployment());
            ClearFiltersCommand = new RelayCommand(_ => ClearFilters());
            ExportExcelCommand = new RelayCommand(_ => ExportToExcel());

            InitializeFilters();
            LoadEmployments();
        }

        private void InitializeFilters()
        {
            EmployeeFilters = new ObservableCollection<Employee>();
            DepartmentFilters = new ObservableCollection<Department>();
            PositionFilters = new ObservableCollection<Position>();
            EmployeeFilters.Add(new Employee { ID_Employee = 0, Name = "Все", Surname = "" });
            DepartmentFilters.Add(new Department { ID = 0, Name_Department = "Все" });
            PositionFilters.Add(new Position { ID = 0, Name_Position = "Все" });
            LoadFilterCollections();
            SelectedEmployeeFilter = 0;
            SelectedDepartmentFilter = 0;
            SelectedPositionFilter = 0;
            StartDateFilter = null;
            EndDateFilter = null;
        }

        private void LoadFilterCollections()
        {
            try
            {
                var employees = _employeeService.GetEmployeesWithDetails();
                foreach (var emp in employees) EmployeeFilters.Add(emp);
                var departments = _lookupService.GetDepartments();
                foreach (var dep in departments) DepartmentFilters.Add(dep);
                var positions = _lookupService.GetPositions();
                foreach (var pos in positions) PositionFilters.Add(pos);
            }
            catch (Exception ex) { MessageBox.Show($"Ошибка загрузки фильтров: {ex.Message}"); }
        }

        private void LoadEmployments()
        {
            try
            {
                _allEmployments = new ObservableCollection<Employment>(_employmentService.GetEmploymentsWithDetails());
                FilteredEmployments = CollectionViewSource.GetDefaultView(_allEmployments);
                FilteredEmployments.Filter = FilterEmployment;
                SelectedEmployment = null;
            }
            catch (SqlException ex) { MessageBox.Show($"Ошибка БД при загрузке трудоустройств: {ex.Message}"); }
            catch (Exception ex) { MessageBox.Show($"Ошибка при загрузке трудоустройств: {ex.Message}"); }
        }

        private bool FilterEmployment(object item)
        {
            if (!(item is Employment employment)) return false;

            bool searchTextMatch = true;
            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                string lowerSearch = SearchText.ToLower();
                searchTextMatch = (employment.EmployeeFullName?.ToLower().Contains(lowerSearch) ?? false) ||
                                  (employment.DepartmentName?.ToLower().Contains(lowerSearch) ?? false) ||
                                  (employment.PositionName?.ToLower().Contains(lowerSearch) ?? false) ||
                                  (employment.OrderNumber?.ToLower().Contains(lowerSearch) ?? false);
            }

            bool employeeMatch = (SelectedEmployeeFilter == 0) || (GetEmployeeIdFromOrderId(employment.ID_Order) == SelectedEmployeeFilter);
            bool departmentMatch = (SelectedDepartmentFilter == 0) || (employment.ID_Department == SelectedDepartmentFilter);
            bool positionMatch = (SelectedPositionFilter == 0) || (employment.ID_Position == SelectedPositionFilter);
            bool dateMatch = (!StartDateFilter.HasValue || (employment.DateEmployment.Date >= StartDateFilter.Value.Date)) &&
                             (!EndDateFilter.HasValue || (employment.DateEmployment.Date <= EndDateFilter.Value.Date));


            return searchTextMatch && employeeMatch && departmentMatch && positionMatch && dateMatch;
        }

        private int? GetEmployeeIdFromOrderId(int orderId)
        {
            try
            {
                var order = _orderService.GetOrderById(orderId);
                return order?.ID_Employee;
            }
            catch
            {
                return null;
            }
        }


        private void AddEmployment()
        {
            var newEmployment = new Employment { DateEmployment = DateTime.Today };
            var editViewModel = new EmploymentEditViewModel(newEmployment, _employmentService, _orderService, _employeeService, _lookupService, true);
            var editWindow = new Views.EmploymentEditWindow(editViewModel);
            if (editWindow.ShowDialog() == true) { LoadEmployments(); _ordersViewModel.LoadOrders(); }
        }

        private void EditEmployment()
        {
            if (SelectedEmployment == null) return;
            var employmentToEdit = _employmentService.GetEmploymentById(SelectedEmployment.ID_Employment);
            if (employmentToEdit == null) { MessageBox.Show("Не удалось загрузить данные."); return; }
            var editViewModel = new EmploymentEditViewModel(employmentToEdit, _employmentService, _orderService, _employeeService, _lookupService, false);
            var editWindow = new Views.EmploymentEditWindow(editViewModel);
            if (editWindow.ShowDialog() == true) { LoadEmployments(); _ordersViewModel.LoadOrders(); }
        }

        private void DeleteEmployment()
        {
            if (SelectedEmployment == null) return;
            if (MessageBox.Show($"Удалить запись о трудоустройстве {SelectedEmployment.EmployeeFullName}?\n\nВНИМАНИЕ: Это действие также удалит связанный приказ №{SelectedEmployment.OrderNumber} и все записи, ссылающиеся на него!",
                                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    bool orderSuccess = _orderService.DeleteOrderAndRelatedData(SelectedEmployment.ID_Order);

                    if (orderSuccess) { LoadEmployments(); _ordersViewModel.LoadOrders(); }
                    else { MessageBox.Show("Не удалось удалить связанный приказ."); }
                }
                catch (SqlException ex) { MessageBox.Show($"Ошибка БД: {ex.Message}"); }
                catch (Exception ex) { MessageBox.Show($"Ошибка: {ex.Message}"); }
            }
        }

        private void ClearFilters()
        {
            SetProperty(ref _searchText, string.Empty, nameof(SearchText));
            SelectedEmployeeFilter = 0;
            SelectedDepartmentFilter = 0;
            SelectedPositionFilter = 0;
            StartDateFilter = null;
            EndDateFilter = null;
            FilteredEmployments?.Refresh();
        }

        private void ExportToExcel()
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Filter = "Excel файл (*.xlsx)|*.xlsx",
                Title = "Сохранить трудоустройства как Excel",
                FileName = $"Трудоустройства_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                _excelExportService.ExportToExcel<Employment>(FilteredEmployments, "Трудоустройства", saveFileDialog.FileName);
            }
        }

        private bool CanEditOrDeleteEmployment() => SelectedEmployment != null;

        private void RaiseCanExecuteChangedForAllCommands()
        {
            (EditCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (DeleteCommand as RelayCommand)?.RaiseCanExecuteChanged();
        }
    }
}