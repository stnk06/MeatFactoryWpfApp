using MeatFactoryWpfApp.DataAccess;
using MeatFactoryWpfApp.Infrastructure;
using MeatFactoryWpfApp.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace MeatFactoryWpfApp.ViewModels
{
    public class EmploymentEditViewModel : ObservableObject
    {
        private readonly EmploymentService _employmentService;
        private readonly OrderService _orderService; 
        private readonly EmployeeService _employeeService;
        private readonly DatabaseService _lookupService; 
        private readonly bool _isNew;

        public event EventHandler<bool?> RequestClose;

        private Employment _employment;
        public Employment Employment
        {
            get => _employment;
            set => SetProperty(ref _employment, value);
        }

        private Order _relatedOrder;
        public Order RelatedOrder
        {
            get => _relatedOrder;
            set => SetProperty(ref _relatedOrder, value);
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

        public ObservableCollection<Order> Orders { get; set; } 
        public ObservableCollection<Employee> Employees { get; set; }
        public ObservableCollection<Department> Departments { get; set; }
        public ObservableCollection<Position> Positions { get; set; }
        public ObservableCollection<OrderStatus> OrderStatuses { get; set; }


        private int? _selectedEmployeeIdForNewOrder;
        public int? SelectedEmployeeIdForNewOrder
        {
            get => _selectedEmployeeIdForNewOrder;
            set => SetProperty(ref _selectedEmployeeIdForNewOrder, value);
        }


        public ICommand SaveCommand { get; }

        public EmploymentEditViewModel(Employment employment,
                                       EmploymentService employmentService,
                                       OrderService orderService,
                                       EmployeeService employeeService,
                                       DatabaseService lookupService,
                                       bool isNew)
        {
            _employment = employment ?? throw new ArgumentNullException(nameof(employment));
            _employmentService = employmentService ?? throw new ArgumentNullException(nameof(employmentService));
            _orderService = orderService ?? throw new ArgumentNullException(nameof(orderService));
            _employeeService = employeeService ?? throw new ArgumentNullException(nameof(employeeService));
            _lookupService = lookupService ?? throw new ArgumentNullException(nameof(lookupService));
            _isNew = isNew;

            Title = _isNew ? "Добавление записи о трудоустройстве" : "Редактирование записи о трудоустройстве";
            SaveCommand = new RelayCommand(Save, CanSave);

            Orders = new ObservableCollection<Order>();
            Employees = new ObservableCollection<Employee>();
            Departments = new ObservableCollection<Department>();
            Positions = new ObservableCollection<Position>();
            OrderStatuses = new ObservableCollection<OrderStatus>();

            LoadComboBoxCollections();

            if (_isNew)
            {
                RelatedOrder = new Order { OrderDate = DateTime.Today };
                Employment.DateEmployment = DateTime.Today;
            }
            else
            {
                LoadRelatedOrder();
            }

            CanSave(null);
            (SaveCommand as RelayCommand)?.RaiseCanExecuteChanged();
        }

        private void LoadComboBoxCollections()
        {
            try
            {


                Employees = new ObservableCollection<Employee>(_employeeService.GetEmployeesWithDetails());
                Departments = new ObservableCollection<Department>(_lookupService.GetDepartments());
                Positions = new ObservableCollection<Position>(_lookupService.GetPositions());
                OrderStatuses = new ObservableCollection<OrderStatus>(_lookupService.GetOrderStatuses()); 


                if (!_isNew && Employment != null)
                {

                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных для формы: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Orders = Orders ?? new ObservableCollection<Order>();
                Employees = Employees ?? new ObservableCollection<Employee>();
                Departments = Departments ?? new ObservableCollection<Department>();
                Positions = Positions ?? new ObservableCollection<Position>();
                OrderStatuses = OrderStatuses ?? new ObservableCollection<OrderStatus>();
            }
        }

        private void LoadRelatedOrder()
        {
            if (Employment?.ID_Order > 0)
            {
                try
                {
                    RelatedOrder = _orderService.GetOrderById(Employment.ID_Order);
                    if (RelatedOrder == null)
                    {
                        MessageBox.Show($"Не удалось найти связанный приказ с ID: {Employment.ID_Order}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                        RelatedOrder = new Order();
                    }
                    else
                    {
                        SelectedEmployeeIdForNewOrder = RelatedOrder.ID_Employee;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки связанного приказа: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    RelatedOrder = new Order(); 
                }
            }
            else
            {
                if (!_isNew) MessageBox.Show("ID связанного приказа отсутствует или некорректен.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                RelatedOrder = new Order();
            }
        }


        private bool CanSave(object parameter)
        {
            ErrorMessage = null;
            var errors = new List<string>();

            if (RelatedOrder == null) 
            {
                errors.Add("Ошибка: Объект приказа не инициализирован.");
            }
            else
            {
                if (SelectedEmployeeIdForNewOrder == null || SelectedEmployeeIdForNewOrder <= 0)
                    errors.Add("Необходимо выбрать сотрудника для приказа.");
                if (string.IsNullOrWhiteSpace(RelatedOrder.OrderNumber))
                    errors.Add("Номер приказа обязателен.");
                if (RelatedOrder.OrderDate == null || RelatedOrder.OrderDate == default(DateTime))
                    errors.Add("Дата приказа обязательна.");
                if (RelatedOrder.ID_OrderStatus == null || RelatedOrder.ID_OrderStatus <= 0)
                    errors.Add("Статус приказа обязателен.");
            }

        
            if (Employment == null) 
            {
                errors.Add("Ошибка: Объект трудоустройства не инициализирован.");
            }
            else
            {
                if (Employment.DateEmployment == default(DateTime))
                    errors.Add("Дата трудоустройства обязательна.");
                if (Employment.ID_Department <= 0)
                    errors.Add("Необходимо выбрать отдел.");
                if (Employment.ID_Position <= 0)
                    errors.Add("Необходимо выбрать должность.");
            }


            ErrorMessage = string.Join("\n", errors);
            OnPropertyChanged(nameof(ErrorMessage)); 
            return !errors.Any();
        }

        private void Save(object parameter)
        {
            if (!CanSave(null)) return; 

            if (RelatedOrder == null || Employment == null)
            {
                MessageBox.Show("Ошибка: Не удалось инициализировать данные для сохранения.", "Критическая ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                int orderId = 0;
                bool operationSuccess = false;

                RelatedOrder.ID_Employee = SelectedEmployeeIdForNewOrder;

                if (_isNew)
                {
                    orderId = _orderService.AddOrder(RelatedOrder);

                    if (orderId <= 0)
                    {
                        MessageBox.Show("Не удалось создать приказ. Проверьте введенные данные и журнал ошибок.", "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return; 
                    }

                    Employment.ID_Order = orderId;
                    operationSuccess = _employmentService.AddEmployment(Employment);
                    if (!operationSuccess)
                    {
                        MessageBox.Show("Приказ создан, но не удалось сохранить данные о трудоустройстве. Проверьте введенные данные и журнал ошибок.", "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return; 
                    }
                }
                else 
                {
                    if (RelatedOrder.ID_Order <= 0 && Employment.ID_Order > 0)
                    {
                        RelatedOrder.ID_Order = Employment.ID_Order; 
                    }
                    else if (RelatedOrder.ID_Order <= 0)
                    {
                        MessageBox.Show("Не найден ID связанного приказа для обновления.", "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    orderId = RelatedOrder.ID_Order;

                    // 2. Update Order
                    bool orderUpdateSuccess = _orderService.UpdateOrder(RelatedOrder);
                    if (!orderUpdateSuccess)
                    {
                        // Сообщение об ошибке из OrderService
                        MessageBox.Show("Не удалось обновить данные приказа.", "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    // 3. Update Employment
                    if (Employment.ID_Employment <= 0)
                    {
                        MessageBox.Show("Не найден ID записи о трудоустройстве для обновления.", "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    Employment.ID_Order = orderId;
                    bool employmentUpdateSuccess = _employmentService.UpdateEmployment(Employment);
                    if (!employmentUpdateSuccess)
                    {
                        MessageBox.Show("Не удалось обновить данные о трудоустройстве.", "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    operationSuccess = true;
                }

                if (operationSuccess)
                {
                    bool? result = true;
                    RequestClose?.Invoke(this, result);
                }
            }
            catch (Exception ex) 
            {
                MessageBox.Show($"Произошла непредвиденная ошибка при сохранении: {ex.Message}", "Критическая ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        protected override bool SetProperty<T>(ref T storage, T value, [System.Runtime.CompilerServices.CallerMemberName] string propertyName = null)
        {
            bool result = base.SetProperty(ref storage, value, propertyName);
            if (result && propertyName != nameof(ErrorMessage)) 
            {
                CanSave(null);
                (SaveCommand as RelayCommand)?.RaiseCanExecuteChanged();
            }
            return result;
        }
    }
}

