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
    public class TransfersViewModel : ObservableObject
    {
        private readonly TransferService _transferService;
        private readonly OrderService _orderService;
        private readonly EmployeeService _employeeService;
        private readonly DatabaseService _lookupService;
        private readonly ExcelExportService _excelExportService;
        private readonly OrdersViewModel _ordersViewModel; // Добавлено

        private ObservableCollection<Transfer> _allTransfers;
        private ICollectionView _filteredTransfers;
        private Transfer _selectedTransfer;
        private string _searchText;
        private ObservableCollection<Employee> _employeeFilters;
        private int? _selectedEmployeeFilter;
        private ObservableCollection<Department> _fromDepartmentFilters;
        private int? _selectedFromDepartmentFilter;
        private ObservableCollection<Department> _toDepartmentFilters;
        private int? _selectedToDepartmentFilter;
        private ObservableCollection<Position> _positionFilters;
        private int? _selectedPositionFilter;
        private ObservableCollection<TypeTransfer> _typeTransferFilters;
        private int? _selectedTypeTransferFilter;
        private DateTime? _startDateFilter;
        private DateTime? _endDateFilter;


        public ICollectionView FilteredTransfers { get => _filteredTransfers; set => SetProperty(ref _filteredTransfers, value); }
        public Transfer SelectedTransfer { get => _selectedTransfer; set { if (SetProperty(ref _selectedTransfer, value)) RaiseCanExecuteChangedForAllCommands(); } }
        public string SearchText { get => _searchText; set { if (SetProperty(ref _searchText, value)) FilteredTransfers?.Refresh(); } }
        public ObservableCollection<Employee> EmployeeFilters { get => _employeeFilters; set => SetProperty(ref _employeeFilters, value); }
        public int? SelectedEmployeeFilter { get => _selectedEmployeeFilter; set { if (SetProperty(ref _selectedEmployeeFilter, value)) FilteredTransfers?.Refresh(); } }
        public ObservableCollection<Department> FromDepartmentFilters { get => _fromDepartmentFilters; set => SetProperty(ref _fromDepartmentFilters, value); }
        public int? SelectedFromDepartmentFilter { get => _selectedFromDepartmentFilter; set { if (SetProperty(ref _selectedFromDepartmentFilter, value)) FilteredTransfers?.Refresh(); } }
        public ObservableCollection<Department> ToDepartmentFilters { get => _toDepartmentFilters; set => SetProperty(ref _toDepartmentFilters, value); }
        public int? SelectedToDepartmentFilter { get => _selectedToDepartmentFilter; set { if (SetProperty(ref _selectedToDepartmentFilter, value)) FilteredTransfers?.Refresh(); } }
        public ObservableCollection<Position> PositionFilters { get => _positionFilters; set => SetProperty(ref _positionFilters, value); }
        public int? SelectedPositionFilter { get => _selectedPositionFilter; set { if (SetProperty(ref _selectedPositionFilter, value)) FilteredTransfers?.Refresh(); } }
        public ObservableCollection<TypeTransfer> TypeTransferFilters { get => _typeTransferFilters; set => SetProperty(ref _typeTransferFilters, value); }
        public int? SelectedTypeTransferFilter { get => _selectedTypeTransferFilter; set { if (SetProperty(ref _selectedTypeTransferFilter, value)) FilteredTransfers?.Refresh(); } }
        public DateTime? StartDateFilter { get => _startDateFilter; set { if (SetProperty(ref _startDateFilter, value)) FilteredTransfers?.Refresh(); } }
        public DateTime? EndDateFilter { get => _endDateFilter; set { if (SetProperty(ref _endDateFilter, value)) FilteredTransfers?.Refresh(); } }

        public ICommand AddCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand ClearFiltersCommand { get; }
        public ICommand ExportExcelCommand { get; }

        public TransfersViewModel(TransferService transferService, OrderService orderService, EmployeeService employeeService, DatabaseService lookupService, ExcelExportService excelExportService, OrdersViewModel ordersViewModel) // ИЗМЕНЕНО
        {
            _transferService = transferService;
            _orderService = orderService;
            _employeeService = employeeService;
            _lookupService = lookupService;
            _excelExportService = excelExportService;
            _ordersViewModel = ordersViewModel;

            AddCommand = new RelayCommand(_ => AddTransfer());
            EditCommand = new RelayCommand(_ => EditTransfer(), _ => CanEditOrDeleteTransfer());
            DeleteCommand = new RelayCommand(_ => DeleteTransfer(), _ => CanEditOrDeleteTransfer());
            ClearFiltersCommand = new RelayCommand(_ => ClearFilters());
            ExportExcelCommand = new RelayCommand(_ => ExportToExcel());

            InitializeFilters();
            LoadTransfers();
        }

        private void InitializeFilters()
        {
            EmployeeFilters = new ObservableCollection<Employee>();
            FromDepartmentFilters = new ObservableCollection<Department>();
            ToDepartmentFilters = new ObservableCollection<Department>();
            PositionFilters = new ObservableCollection<Position>();
            TypeTransferFilters = new ObservableCollection<TypeTransfer>();
            EmployeeFilters.Add(new Employee { ID_Employee = 0, Name = "Все", Surname = "" });
            FromDepartmentFilters.Add(new Department { ID = 0, Name_Department = "Все" });
            ToDepartmentFilters.Add(new Department { ID = 0, Name_Department = "Все" });
            PositionFilters.Add(new Position { ID = 0, Name_Position = "Все" });
            TypeTransferFilters.Add(new TypeTransfer { ID_TypeTransfer = 0, TypeTransferName = "Все" });
            LoadFilterCollections();
            SelectedEmployeeFilter = 0;
            SelectedFromDepartmentFilter = 0;
            SelectedToDepartmentFilter = 0;
            SelectedPositionFilter = 0;
            SelectedTypeTransferFilter = 0;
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
                foreach (var dep in departments) { FromDepartmentFilters.Add(dep); ToDepartmentFilters.Add(dep); }
                var positions = _lookupService.GetPositions();
                foreach (var pos in positions) PositionFilters.Add(pos);
                var types = _lookupService.GetTypeTransfers();
                foreach (var type in types) TypeTransferFilters.Add(type);
            }
            catch (Exception ex) { MessageBox.Show($"Ошибка загрузки фильтров: {ex.Message}"); }
        }

        private void LoadTransfers()
        {
            try
            {
                _allTransfers = new ObservableCollection<Transfer>(_transferService.GetTransfersWithDetails());
                FilteredTransfers = CollectionViewSource.GetDefaultView(_allTransfers);
                FilteredTransfers.Filter = FilterTransfer;
                SelectedTransfer = null;
            }
            catch (SqlException ex) { MessageBox.Show($"Ошибка БД при загрузке переводов: {ex.Message}"); }
            catch (Exception ex) { MessageBox.Show($"Ошибка при загрузке переводов: {ex.Message}"); }
        }

        private bool FilterTransfer(object item)
        {
            if (!(item is Transfer transfer)) return false;

            bool searchTextMatch = true;
            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                string lowerSearch = SearchText.ToLower();
                searchTextMatch = (transfer.EmployeeFullName?.ToLower().Contains(lowerSearch) ?? false) ||
                                  (transfer.FromDepartmentName?.ToLower().Contains(lowerSearch) ?? false) ||
                                  (transfer.ToDepartmentName?.ToLower().Contains(lowerSearch) ?? false) ||
                                  (transfer.NewPositionName?.ToLower().Contains(lowerSearch) ?? false) ||
                                  (transfer.TypeTransferName?.ToLower().Contains(lowerSearch) ?? false) ||
                                  (transfer.OrderNumber?.ToLower().Contains(lowerSearch) ?? false);
            }

            bool employeeMatch = (SelectedEmployeeFilter == 0) || GetEmployeeIdFromOrderId(transfer.ID_Order) == SelectedEmployeeFilter;
            bool fromDepMatch = (SelectedFromDepartmentFilter == 0) || (transfer.WhereFrom_ID_Department == SelectedFromDepartmentFilter);
            bool toDepMatch = (SelectedToDepartmentFilter == 0) || (transfer.Where_ID_Department == SelectedToDepartmentFilter);
            bool posMatch = (SelectedPositionFilter == 0) || (transfer.ID_Position == SelectedPositionFilter);
            bool typeMatch = (SelectedTypeTransferFilter == 0) || (transfer.ID_TypeTransfer == SelectedTypeTransferFilter);
            bool dateMatch = (!StartDateFilter.HasValue || (transfer.TransferDate.Date >= StartDateFilter.Value.Date)) &&
                             (!EndDateFilter.HasValue || (transfer.TransferDate.Date <= EndDateFilter.Value.Date));

            return searchTextMatch && employeeMatch && fromDepMatch && toDepMatch && posMatch && typeMatch && dateMatch;
        }

        private int? GetEmployeeIdFromOrderId(int orderId)
        {
            try { return _orderService.GetOrderById(orderId)?.ID_Employee; } catch { return null; }
        }

        private void AddTransfer()
        {
            var newTransfer = new Transfer { TransferDate = DateTime.Today };
            var editViewModel = new TransferEditViewModel(newTransfer, _transferService, _orderService, _employeeService, _lookupService, true);
            var editWindow = new Views.TransferEditWindow(editViewModel);
            if (editWindow.ShowDialog() == true) { LoadTransfers(); _ordersViewModel.LoadOrders(); }
        }

        private void EditTransfer()
        {
            if (SelectedTransfer == null) return;
            var transferToEdit = _transferService.GetTransferById(SelectedTransfer.ID_Transfer);
            if (transferToEdit == null) { MessageBox.Show("Не удалось загрузить данные."); return; }
            var editViewModel = new TransferEditViewModel(transferToEdit, _transferService, _orderService, _employeeService, _lookupService, false);
            var editWindow = new Views.TransferEditWindow(editViewModel);
            if (editWindow.ShowDialog() == true) { LoadTransfers(); _ordersViewModel.LoadOrders(); }
        }

        private void DeleteTransfer()
        {
            if (SelectedTransfer == null) return;
            if (MessageBox.Show($"Удалить запись о переводе {SelectedTransfer.EmployeeFullName}?\n\nВНИМАНИЕ: Это действие также удалит связанный приказ №{SelectedTransfer.OrderNumber} и все записи, ссылающиеся на него!",
                                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    bool success = _orderService.DeleteOrderAndRelatedData(SelectedTransfer.ID_Order);
                    if (success) { LoadTransfers(); _ordersViewModel.LoadOrders(); }
                    else { MessageBox.Show("Не удалось удалить связанный приказ."); }
                }
                catch (Exception ex) { MessageBox.Show($"Ошибка: {ex.Message}"); }
            }
        }

        private void ClearFilters()
        {
            SetProperty(ref _searchText, string.Empty, nameof(SearchText));
            SelectedEmployeeFilter = 0;
            SelectedFromDepartmentFilter = 0;
            SelectedToDepartmentFilter = 0;
            SelectedPositionFilter = 0;
            SelectedTypeTransferFilter = 0;
            StartDateFilter = null;
            EndDateFilter = null;
            FilteredTransfers?.Refresh();
        }

        private void ExportToExcel()
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Filter = "Excel файл (*.xlsx)|*.xlsx",
                Title = "Сохранить переводы как Excel",
                FileName = $"Переводы_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                _excelExportService.ExportToExcel<Transfer>(FilteredTransfers, "Переводы", saveFileDialog.FileName);
            }
        }


        private bool CanEditOrDeleteTransfer() => SelectedTransfer != null;
        private void RaiseCanExecuteChangedForAllCommands()
        {
            (EditCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (DeleteCommand as RelayCommand)?.RaiseCanExecuteChanged();
        }
    }
}