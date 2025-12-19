using MeatFactoryWpfApp.DataAccess;
using MeatFactoryWpfApp.Infrastructure;
using MeatFactoryWpfApp.Models;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace MeatFactoryWpfApp.ViewModels
{
    public class OrderEditViewModel : ObservableObject
    {
        private readonly OrderService _orderService;
        private readonly EmployeeService _employeeService; 
        private readonly DatabaseService _lookupService; 
        private readonly bool _isNew;

        public event EventHandler<bool?> RequestClose;

        private Order _order;
        public Order Order
        {
            get => _order;
            set => SetProperty(ref _order, value);
        }

        private string _title;
        public string Title
        {
            get => _title;
            set => SetProperty(ref _title, value);
        }

        private string _errorMessage;
        public string ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value);
        }

        public ObservableCollection<Employee> Employees { get; set; }
        public ObservableCollection<OrderStatus> OrderStatuses { get; set; }

        public ICommand SaveCommand { get; }

        public OrderEditViewModel(Order order, OrderService orderService, EmployeeService employeeService, DatabaseService lookupService, bool isNew)
        {
            _order = order;
            _orderService = orderService;
            _employeeService = employeeService; 
            _lookupService = lookupService; 
            _isNew = isNew;

            Title = _isNew ? "Добавление приказа" : "Редактирование приказа";
            LoadLookups();

            SaveCommand = new RelayCommand(Save, CanSave);
            ValidateOrder(); 
        }

        private void LoadLookups()
        {
            try
            {
                Employees = new ObservableCollection<Employee>(_employeeService.GetEmployeesWithDetails().OrderBy(e => e.Surname).ThenBy(e => e.Name));
                OrderStatuses = new ObservableCollection<OrderStatus>(_lookupService.GetOrderStatuses().OrderBy(s => s.OrderStatusName));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки справочников: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Employees = new ObservableCollection<Employee>();
                OrderStatuses = new ObservableCollection<OrderStatus>();
            }
        }

        private bool CanSave(object parameter)
        {
            return ValidateOrder();
        }

        private void Save(object parameter)
        {
            if (!ValidateOrder())
            {
                ((RelayCommand)SaveCommand).RaiseCanExecuteChanged();
                return;
            }

            try
            {
                if (_isNew)
                {
                    _orderService.AddOrder(Order);
                }
                else
                {
                    _orderService.UpdateOrder(Order);
                }
                RequestClose?.Invoke(this, true);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении приказа: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool ValidateOrder()
        {
            var errors = new System.Collections.Generic.List<string>();

            if (string.IsNullOrWhiteSpace(Order.OrderNumber))
                errors.Add("Номер приказа обязателен.");

            if (!Order.OrderDate.HasValue)
                errors.Add("Дата приказа обязательна.");

            if (!Order.ID_Employee.HasValue || Order.ID_Employee <= 0)
                errors.Add("Сотрудник обязателен.");

            if (!Order.ID_OrderStatus.HasValue || Order.ID_OrderStatus <= 0)
                errors.Add("Статус приказа обязателен.");


            ErrorMessage = string.Join("\n", errors);
            OnPropertyChanged(nameof(ErrorMessage));
            return !errors.Any();
        }

        protected override bool SetProperty<T>(ref T storage, T value, string propertyName = null)
        {
            bool result = base.SetProperty(ref storage, value, propertyName);
            if (result && propertyName != nameof(ErrorMessage))
            {
                ValidateOrder();
                ((RelayCommand)SaveCommand)?.RaiseCanExecuteChanged();
            }
            return result;
        }
    }
}
