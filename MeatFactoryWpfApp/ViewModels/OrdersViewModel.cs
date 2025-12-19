using MeatFactoryWpfApp.DataAccess;
using MeatFactoryWpfApp.Infrastructure;
using MeatFactoryWpfApp.Models;
using Microsoft.Win32;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;

namespace MeatFactoryWpfApp.ViewModels
{
    public class OrdersViewModel : ObservableObject
    {
        private readonly OrderService _orderService;
        private readonly EmployeeService _employeeService;
        private readonly DatabaseService _lookupService;
        private readonly ExcelExportService _excelExportService;
        private readonly WordExportService _wordExportService;

        private ObservableCollection<Order> _allOrders;
        private ICollectionView _filteredOrders;
        private Order _selectedOrder;
        private string _searchText;
        private ObservableCollection<Employee> _employeeFilters;
        private int? _selectedEmployeeFilter;
        private ObservableCollection<OrderStatus> _statusFilters;
        private int? _selectedStatusFilter;
        private DateTime? _startDateFilter;
        private DateTime? _endDateFilter;

        public ICollectionView FilteredOrders { get => _filteredOrders; set => SetProperty(ref _filteredOrders, value); }
        public Order SelectedOrder { get => _selectedOrder; set { if (SetProperty(ref _selectedOrder, value)) RaiseCanExecuteChangedForAllCommands(); } }
        public string SearchText { get => _searchText; set { if (SetProperty(ref _searchText, value)) { OnPropertyChanged(nameof(SearchText)); } } }
        public ObservableCollection<Employee> EmployeeFilters { get => _employeeFilters; set => SetProperty(ref _employeeFilters, value); }
        public int? SelectedEmployeeFilter { get => _selectedEmployeeFilter; set { if (SetProperty(ref _selectedEmployeeFilter, value)) FilteredOrders?.Refresh(); } }
        public ObservableCollection<OrderStatus> StatusFilters { get => _statusFilters; set => SetProperty(ref _statusFilters, value); }
        public int? SelectedStatusFilter { get => _selectedStatusFilter; set { if (SetProperty(ref _selectedStatusFilter, value)) FilteredOrders?.Refresh(); } }
        public DateTime? StartDateFilter { get => _startDateFilter; set { if (SetProperty(ref _startDateFilter, value)) FilteredOrders?.Refresh(); } }
        public DateTime? EndDateFilter { get => _endDateFilter; set { if (SetProperty(ref _endDateFilter, value)) FilteredOrders?.Refresh(); } }

        public ICommand AddCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand ClearFiltersCommand { get; }
        public ICommand ExportExcelCommand { get; }
        public ICommand ExportWordCommand { get; }

        public OrdersViewModel(OrderService orderService, EmployeeService employeeService, DatabaseService lookupService, ExcelExportService excelExportService, WordExportService wordExportService)
        {
            _orderService = orderService;
            _employeeService = employeeService;
            _lookupService = lookupService;
            _excelExportService = excelExportService;
            _wordExportService = wordExportService;

            AddCommand = new RelayCommand(_ => AddOrder());
            EditCommand = new RelayCommand(_ => EditOrder(), _ => CanEditOrDeleteOrder());
            DeleteCommand = new RelayCommand(_ => DeleteOrder(), _ => CanEditOrDeleteOrder());
            ClearFiltersCommand = new RelayCommand(_ => ClearFilters());
            ExportExcelCommand = new RelayCommand(_ => ExportToExcel());
            ExportWordCommand = new RelayCommand(_ => ExportToWord(), _ => CanEditOrDeleteOrder());

            InitializeFilters();
            LoadOrders();
        }

        private void InitializeFilters()
        {
            EmployeeFilters = new ObservableCollection<Employee>();
            StatusFilters = new ObservableCollection<OrderStatus>();
            EmployeeFilters.Add(new Employee { ID_Employee = 0, Name = "Все", Surname = "" });
            StatusFilters.Add(new OrderStatus { ID_OrderStatus = 0, OrderStatusName = "Все" });
            LoadFilterCollections();
            SelectedEmployeeFilter = 0;
            SelectedStatusFilter = 0;
        }

        private void LoadFilterCollections()
        {
            try
            {
                var employees = _employeeService.GetEmployeesWithDetails();
                foreach (var emp in employees) EmployeeFilters.Add(emp);
                var statuses = _lookupService.GetOrderStatuses();
                foreach (var status in statuses) StatusFilters.Add(status);
            }
            catch (Exception ex) { MessageBox.Show($"Ошибка: {ex.Message}"); }
        }

        // ИЗМЕНЕНО: Метод сделан публичным для вызова из других ViewModel
        public void LoadOrders()
        {
            try
            {
                _allOrders = new ObservableCollection<Order>(_orderService.GetOrdersWithDetails());
                FilteredOrders = CollectionViewSource.GetDefaultView(_allOrders);
                FilteredOrders.Filter = FilterOrder;
                SelectedOrder = null;
            }
            catch (Exception ex) { MessageBox.Show($"Ошибка: {ex.Message}"); }
        }

        private bool FilterOrder(object item)
        {
            if (!(item is Order order)) return false;

            bool employeeMatch = (SelectedEmployeeFilter == 0) || (order.ID_Employee == SelectedEmployeeFilter);
            bool statusMatch = (SelectedStatusFilter == 0) || (order.ID_OrderStatus == SelectedStatusFilter);
            bool dateMatch = (!StartDateFilter.HasValue || (order.OrderDate.HasValue && order.OrderDate.Value.Date >= StartDateFilter.Value.Date)) &&
                             (!EndDateFilter.HasValue || (order.OrderDate.HasValue && order.OrderDate.Value.Date <= EndDateFilter.Value.Date));

            return employeeMatch && statusMatch && dateMatch;
        }

        private void AddOrder()
        {
            var newOrder = new Order { OrderDate = DateTime.Today };
            var editViewModel = new OrderEditViewModel(newOrder, _orderService, _employeeService, _lookupService, true);
            var editWindow = new Views.OrderEditWindow(editViewModel);
            if (editWindow.ShowDialog() == true) { LoadOrders(); }
        }

        private void EditOrder()
        {
            if (SelectedOrder == null) return;
            var orderToEdit = _orderService.GetOrderById(SelectedOrder.ID_Order);
            if (orderToEdit == null) return;
            var editViewModel = new OrderEditViewModel(orderToEdit, _orderService, _employeeService, _lookupService, false);
            var editWindow = new Views.OrderEditWindow(editViewModel);
            if (editWindow.ShowDialog() == true) { LoadOrders(); }
        }

        private void DeleteOrder()
        {
            if (SelectedOrder == null) return;
            if (MessageBox.Show($"Удалить приказ №{SelectedOrder.OrderNumber}?", "Удаление", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    if (_orderService.DeleteOrderAndRelatedData(SelectedOrder.ID_Order)) LoadOrders();
                }
                catch (Exception ex) { MessageBox.Show($"Ошибка: {ex.Message}"); }
            }
        }

        private void ClearFilters()
        {
            SearchText = string.Empty;
            SelectedEmployeeFilter = 0;
            SelectedStatusFilter = 0;
            StartDateFilter = null;
            EndDateFilter = null;
            FilteredOrders?.Refresh();
        }

        private void ExportToExcel()
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", FileName = $"Приказы_{DateTime.Now:yyyyMMdd}.xlsx" };
            if (saveFileDialog.ShowDialog() == true) _excelExportService.ExportToExcel<Order>(FilteredOrders, "Приказы", saveFileDialog.FileName);
        }

        private void ExportToWord()
        {
            if (SelectedOrder == null) return;
            SaveFileDialog saveFileDialog = new SaveFileDialog { Filter = "Word (*.doc)|*.doc", FileName = $"Приказ_{SelectedOrder.OrderNumber}.doc" };
            if (saveFileDialog.ShowDialog() == true) _wordExportService.ExportOrderToWord(SelectedOrder, saveFileDialog.FileName);
        }

        private bool CanEditOrDeleteOrder() => SelectedOrder != null;
        private void RaiseCanExecuteChangedForAllCommands() { (EditCommand as RelayCommand)?.RaiseCanExecuteChanged(); (DeleteCommand as RelayCommand)?.RaiseCanExecuteChanged(); (ExportWordCommand as RelayCommand)?.RaiseCanExecuteChanged(); }
    }
}