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
    public class DismissalsViewModel : ObservableObject
    {
        private readonly DismissalService _dismissalService;
        private readonly OrderService _orderService;
        private readonly EmployeeService _employeeService;
        private readonly DatabaseService _lookupService;
        private readonly ExcelExportService _excelExportService;
        private readonly PdfExportService _pdfExportService;
        private readonly OrdersViewModel _ordersViewModel; // Добавлено

        private ObservableCollection<Dismissal> _allDismissals;
        private ICollectionView _filteredDismissals;
        private Dismissal _selectedDismissal;
        private string _searchText;
        // Фильтры
        private ObservableCollection<Employee> _employeeFilters;
        private int? _selectedEmployeeFilter;
        private DateTime? _startDateFilter;
        private DateTime? _endDateFilter;

        public ICollectionView FilteredDismissals { get => _filteredDismissals; set => SetProperty(ref _filteredDismissals, value); }
        public Dismissal SelectedDismissal { get => _selectedDismissal; set { if (SetProperty(ref _selectedDismissal, value)) RaiseCanExecuteChangedForAllCommands(); } }
        public string SearchText { get => _searchText; set { if (SetProperty(ref _searchText, value)) FilteredDismissals?.Refresh(); } }
        // --- Свойства для фильтров ---
        public ObservableCollection<Employee> EmployeeFilters { get => _employeeFilters; set => SetProperty(ref _employeeFilters, value); }
        public int? SelectedEmployeeFilter { get => _selectedEmployeeFilter; set { if (SetProperty(ref _selectedEmployeeFilter, value)) FilteredDismissals?.Refresh(); } }
        public DateTime? StartDateFilter { get => _startDateFilter; set { if (SetProperty(ref _startDateFilter, value)) FilteredDismissals?.Refresh(); } }
        public DateTime? EndDateFilter { get => _endDateFilter; set { if (SetProperty(ref _endDateFilter, value)) FilteredDismissals?.Refresh(); } }
        // --- Конец свойств для фильтров ---

        public ICommand AddCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand ClearFiltersCommand { get; }
        public ICommand ExportExcelCommand { get; } // Команда для Excel
        public ICommand ExportPdfCommand { get; }   // Команда для PDF

        public DismissalsViewModel(DismissalService dismissalService, OrderService orderService, EmployeeService employeeService, DatabaseService lookupService, ExcelExportService excelExportService, PdfExportService pdfExportService, OrdersViewModel ordersViewModel) // ИЗМЕНЕНО
        {
            _dismissalService = dismissalService;
            _orderService = orderService;
            _employeeService = employeeService;
            _lookupService = lookupService;
            _excelExportService = excelExportService; // Сохраняем
            _pdfExportService = pdfExportService;     // Сохраняем
            _ordersViewModel = ordersViewModel;

            AddCommand = new RelayCommand(_ => AddDismissal());
            EditCommand = new RelayCommand(_ => EditDismissal(), _ => CanEditOrDeleteDismissal());
            DeleteCommand = new RelayCommand(_ => DeleteDismissal(), _ => CanEditOrDeleteDismissal());
            ClearFiltersCommand = new RelayCommand(_ => ClearFilters());
            ExportExcelCommand = new RelayCommand(_ => ExportToExcel()); // Инициализация команды
            ExportPdfCommand = new RelayCommand(_ => ExportToPdf());     // Инициализация команды

            InitializeFilters();
            LoadDismissals();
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

        private void LoadDismissals()
        {
            try
            {
                _allDismissals = new ObservableCollection<Dismissal>(_dismissalService.GetDismissalsWithDetails());
                FilteredDismissals = CollectionViewSource.GetDefaultView(_allDismissals);
                FilteredDismissals.Filter = FilterDismissal;
                SelectedDismissal = null;
            }
            catch (SqlException ex) { MessageBox.Show($"Ошибка БД при загрузке увольнений: {ex.Message}"); }
            catch (Exception ex) { MessageBox.Show($"Ошибка при загрузке увольнений: {ex.Message}"); }
        }

        private bool FilterDismissal(object item)
        {
            if (!(item is Dismissal dismissal)) return false;
            // Поиск по тексту
            bool searchTextMatch = true;
            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                string lowerSearch = SearchText.ToLower();
                searchTextMatch = (dismissal.EmployeeFullName?.ToLower().Contains(lowerSearch) ?? false) ||
                                  (dismissal.Compensation.ToString().Contains(lowerSearch)) ||
                                  (dismissal.OrderNumber?.ToLower().Contains(lowerSearch) ?? false);
            }
            // Фильтры
            bool employeeMatch = SelectedEmployeeFilter == 0 || GetEmployeeIdFromOrderId(dismissal.ID_Order) == SelectedEmployeeFilter;
            // Корректная проверка диапазона дат
            bool dateMatch = (!StartDateFilter.HasValue || dismissal.DateDismissal.Date >= StartDateFilter.Value.Date) &&
                             (!EndDateFilter.HasValue || dismissal.DateDismissal.Date <= EndDateFilter.Value.Date);


            return searchTextMatch && employeeMatch && dateMatch;
        }

        private int? GetEmployeeIdFromOrderId(int orderId)
        {
            try { return _orderService.GetOrderById(orderId)?.ID_Employee; } catch { return null; }
        }


        private void AddDismissal()
        {
            var newDismissal = new Dismissal { DateDismissal = DateTime.Today, Compensation = 0 };
            var editViewModel = new DismissalEditViewModel(newDismissal, _dismissalService, _orderService, _employeeService, _lookupService, true);
            var editWindow = new Views.DismissalEditWindow(editViewModel);
            if (editWindow.ShowDialog() == true) { LoadDismissals(); _ordersViewModel.LoadOrders(); }
        }

        private void EditDismissal()
        {
            if (SelectedDismissal == null) return;
            var dismissalToEdit = _dismissalService.GetDismissalById(SelectedDismissal.ID_Dismissal);
            if (dismissalToEdit == null) { MessageBox.Show("Не удалось загрузить данные."); return; }
            var editViewModel = new DismissalEditViewModel(dismissalToEdit, _dismissalService, _orderService, _employeeService, _lookupService, false);
            var editWindow = new Views.DismissalEditWindow(editViewModel);
            if (editWindow.ShowDialog() == true) { LoadDismissals(); _ordersViewModel.LoadOrders(); }
        }

        private void DeleteDismissal()
        {
            if (SelectedDismissal == null) return;
            if (MessageBox.Show($"Удалить запись об увольнении {SelectedDismissal.EmployeeFullName}?\n\nВНИМАНИЕ: Это действие также удалит связанный приказ №{SelectedDismissal.OrderNumber} и все записи, ссылающиеся на него!",
                                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    bool success = _orderService.DeleteOrderAndRelatedData(SelectedDismissal.ID_Order); // Удаляем через приказ
                    if (success) { LoadDismissals(); _ordersViewModel.LoadOrders(); }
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
            FilteredDismissals?.Refresh();
        }

        // --- Методы экспорта ---
        private void ExportToExcel()
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Filter = "Excel файл (*.xlsx)|*.xlsx",
                Title = "Сохранить увольнения как Excel",
                FileName = $"Увольнения_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx"
            };
            if (saveFileDialog.ShowDialog() == true)
            {
                _excelExportService.ExportToExcel<Dismissal>(FilteredDismissals, "Увольнения", saveFileDialog.FileName);
            }
        }

        private void ExportToPdf()
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog
            {
                Filter = "PDF файл (*.pdf)|*.pdf",
                Title = "Сохранить увольнения как PDF",
                FileName = $"Увольнения_{DateTime.Now:yyyyMMdd_HHmmss}.pdf"
            };
            if (saveFileDialog.ShowDialog() == true)
            {
                _pdfExportService.ExportDismissalsToPdf(FilteredDismissals, saveFileDialog.FileName); // Используем метод для увольнений
            }
        }


        private bool CanEditOrDeleteDismissal() => SelectedDismissal != null;
        private void RaiseCanExecuteChangedForAllCommands()
        {
            (EditCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (DeleteCommand as RelayCommand)?.RaiseCanExecuteChanged();
        }
    }
}