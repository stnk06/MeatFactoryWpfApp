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
    public class EncouragementsViewModel : ObservableObject
    {
        private readonly EncouragementService _encouragementService;
        private readonly OrderService _orderService;
        private readonly EmployeeService _employeeService;
        private readonly DatabaseService _lookupService;
        private readonly ExcelExportService _excelExportService;
        private readonly OrdersViewModel _ordersViewModel; // Добавлено

        private ObservableCollection<Encouragement> _allEncouragements;
        private ICollectionView _filteredEncouragements;
        private Encouragement _selectedEncouragement;
        private string _searchText;

        private ObservableCollection<Employee> _employeeFilters;
        private int? _selectedEmployeeFilter;
        private ObservableCollection<TypeEncouragement> _typeEncouragementFilters;
        private int? _selectedTypeEncouragementFilter;
        private DateTime? _startDateFilter;
        private DateTime? _endDateFilter;


        public ICollectionView FilteredEncouragements { get => _filteredEncouragements; set => SetProperty(ref _filteredEncouragements, value); }
        public Encouragement SelectedEncouragement { get => _selectedEncouragement; set { if (SetProperty(ref _selectedEncouragement, value)) RaiseCanExecuteChangedForAllCommands(); } }
        public string SearchText { get => _searchText; set { if (SetProperty(ref _searchText, value)) FilteredEncouragements?.Refresh(); } }
        public ObservableCollection<Employee> EmployeeFilters { get => _employeeFilters; set => SetProperty(ref _employeeFilters, value); }
        public int? SelectedEmployeeFilter { get => _selectedEmployeeFilter; set { if (SetProperty(ref _selectedEmployeeFilter, value)) FilteredEncouragements?.Refresh(); } }
        public ObservableCollection<TypeEncouragement> TypeEncouragementFilters { get => _typeEncouragementFilters; set => SetProperty(ref _typeEncouragementFilters, value); }
        public int? SelectedTypeEncouragementFilter { get => _selectedTypeEncouragementFilter; set { if (SetProperty(ref _selectedTypeEncouragementFilter, value)) FilteredEncouragements?.Refresh(); } }
        public DateTime? StartDateFilter { get => _startDateFilter; set { if (SetProperty(ref _startDateFilter, value)) FilteredEncouragements?.Refresh(); } }
        public DateTime? EndDateFilter { get => _endDateFilter; set { if (SetProperty(ref _endDateFilter, value)) FilteredEncouragements?.Refresh(); } }

        public ICommand AddCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand ClearFiltersCommand { get; }
        public ICommand ExportExcelCommand { get; }

        public EncouragementsViewModel(EncouragementService encouragementService, OrderService orderService, EmployeeService employeeService, DatabaseService lookupService, ExcelExportService excelExportService, OrdersViewModel ordersViewModel) // ИЗМЕНЕНО
        {
            _encouragementService = encouragementService;
            _orderService = orderService;
            _employeeService = employeeService;
            _lookupService = lookupService;
            _excelExportService = excelExportService;
            _ordersViewModel = ordersViewModel;

            AddCommand = new RelayCommand(_ => AddEncouragement());
            EditCommand = new RelayCommand(_ => EditEncouragement(), _ => CanEditOrDeleteEncouragement());
            DeleteCommand = new RelayCommand(_ => DeleteEncouragement(), _ => CanEditOrDeleteEncouragement());
            ClearFiltersCommand = new RelayCommand(_ => ClearFilters());
            ExportExcelCommand = new RelayCommand(_ => ExportToExcel());

            InitializeFilters();
            LoadEncouragements();
        }

        private void InitializeFilters()
        {
            EmployeeFilters = new ObservableCollection<Employee>();
            TypeEncouragementFilters = new ObservableCollection<TypeEncouragement>();
            EmployeeFilters.Add(new Employee { ID_Employee = 0, Name = "Все", Surname = "" });
            TypeEncouragementFilters.Add(new TypeEncouragement { ID_TypeEncouragement = 0, TypeEncouragementName = "Все" });
            LoadFilterCollections();
            SelectedEmployeeFilter = 0;
            SelectedTypeEncouragementFilter = 0;
            StartDateFilter = null;
            EndDateFilter = null;
        }

        private void LoadFilterCollections()
        {
            try
            {
                var employees = _employeeService.GetEmployeesWithDetails();
                foreach (var emp in employees) EmployeeFilters.Add(emp);
                var types = _lookupService.GetTypeEncouragements();
                foreach (var type in types) TypeEncouragementFilters.Add(type);
            }
            catch (Exception ex) { MessageBox.Show($"Ошибка загрузки фильтров: {ex.Message}"); }
        }

        private void LoadEncouragements()
        {
            try
            {
                _allEncouragements = new ObservableCollection<Encouragement>(_encouragementService.GetEncouragementsWithDetails());
                FilteredEncouragements = CollectionViewSource.GetDefaultView(_allEncouragements);
                FilteredEncouragements.Filter = FilterEncouragement;
                SelectedEncouragement = null;
            }
            catch (SqlException ex) { MessageBox.Show($"Ошибка БД при загрузке поощрений: {ex.Message}"); }
            catch (Exception ex) { MessageBox.Show($"Ошибка при загрузке поощрений: {ex.Message}"); }
        }

        private bool FilterEncouragement(object item)
        {
            if (!(item is Encouragement encouragement)) return false;

            bool searchTextMatch = true;
            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                string lowerSearch = SearchText.ToLower();
                searchTextMatch = (encouragement.EmployeeFullName?.ToLower().Contains(lowerSearch) ?? false) ||
                                  (encouragement.TypeEncouragementName?.ToLower().Contains(lowerSearch) ?? false) ||
                                  (encouragement.Sum.ToString().Contains(lowerSearch)) ||
                                  (encouragement.OrderNumber?.ToLower().Contains(lowerSearch) ?? false);
            }

            bool employeeMatch = (SelectedEmployeeFilter == 0) || GetEmployeeIdFromOrderId(encouragement.ID_Order) == SelectedEmployeeFilter;
            bool typeMatch = (SelectedTypeEncouragementFilter == 0) || (encouragement.ID_TypeEncouragement == SelectedTypeEncouragementFilter);
            bool dateMatch = (!StartDateFilter.HasValue || (encouragement.DateOfIssue.Date >= StartDateFilter.Value.Date)) &&
                             (!EndDateFilter.HasValue || (encouragement.DateOfIssue.Date <= EndDateFilter.Value.Date));

            return searchTextMatch && employeeMatch && typeMatch && dateMatch;
        }

        private int? GetEmployeeIdFromOrderId(int orderId)
        {
            try { return _orderService.GetOrderById(orderId)?.ID_Employee; } catch { return null; }
        }

        private void AddEncouragement()
        {
            var newEncouragement = new Encouragement { DateOfIssue = DateTime.Today, Sum = 0 };
            var editViewModel = new EncouragementEditViewModel(newEncouragement, _encouragementService, _orderService, _employeeService, _lookupService, true);
            var editWindow = new Views.EncouragementEditWindow(editViewModel);
            if (editWindow.ShowDialog() == true) { LoadEncouragements(); _ordersViewModel.LoadOrders(); }
        }

        private void EditEncouragement()
        {
            if (SelectedEncouragement == null) return;
            var encouragementToEdit = _encouragementService.GetEncouragementById(SelectedEncouragement.ID_Encouragement);
            if (encouragementToEdit == null) { MessageBox.Show("Не удалось загрузить данные."); return; }
            var editViewModel = new EncouragementEditViewModel(encouragementToEdit, _encouragementService, _orderService, _employeeService, _lookupService, false);
            var editWindow = new Views.EncouragementEditWindow(editViewModel);
            if (editWindow.ShowDialog() == true) { LoadEncouragements(); _ordersViewModel.LoadOrders(); }
        }

        private void DeleteEncouragement()
        {
            if (SelectedEncouragement == null) return;
            if (MessageBox.Show($"Удалить запись о поощрении {SelectedEncouragement.EmployeeFullName}?\n\nВНИМАНИЕ: Это действие также удалит связанный приказ №{SelectedEncouragement.OrderNumber} и все записи, ссылающиеся на него!",
                                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    bool success = _orderService.DeleteOrderAndRelatedData(SelectedEncouragement.ID_Order);
                    if (success) { LoadEncouragements(); _ordersViewModel.LoadOrders(); }
                    else { MessageBox.Show("Не удалось удалить связанный приказ."); }
                }
                catch (Exception ex) { MessageBox.Show($"Ошибка: {ex.Message}"); }
            }
        }

        private void ClearFilters()
        {
            SetProperty(ref _searchText, string.Empty, nameof(SearchText));
            SelectedEmployeeFilter = 0;
            SelectedTypeEncouragementFilter = 0;
            StartDateFilter = null;
            EndDateFilter = null;
            FilteredEncouragements?.Refresh();
        }
        private void ExportToExcel()
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Filter = "Excel файл (*.xlsx)|*.xlsx",
                Title = "Сохранить поощрения как Excel",
                FileName = $"Поощрения_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx"
            };
            if (saveFileDialog.ShowDialog() == true)
            {
                _excelExportService.ExportToExcel<Encouragement>(FilteredEncouragements, "Поощрения", saveFileDialog.FileName);
            }
        }

        private bool CanEditOrDeleteEncouragement() => SelectedEncouragement != null;
        private void RaiseCanExecuteChangedForAllCommands()
        {
            (EditCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (DeleteCommand as RelayCommand)?.RaiseCanExecuteChanged();
        }
    }
}