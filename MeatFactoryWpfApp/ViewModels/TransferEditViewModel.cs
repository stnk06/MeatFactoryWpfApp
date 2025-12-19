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
    public class TransferEditViewModel : ObservableObject
    {
        private readonly TransferService _transferService;
        private readonly OrderService _orderService;
        private readonly EmployeeService _employeeService;
        private readonly DatabaseService _lookupService;
        private readonly bool _isNew;

        public event EventHandler<bool?> RequestClose;

        private Transfer _transfer;
        public Transfer Transfer { get => _transfer; set => SetProperty(ref _transfer, value); }

        private Order _relatedOrder;
        public Order RelatedOrder { get => _relatedOrder; set => SetProperty(ref _relatedOrder, value); }

        private string _title;
        public string Title { get => _title; set => SetProperty(ref _title, value); }

        private string _errorMessage;
        public string ErrorMessage { get => _errorMessage; set => SetProperty(ref _errorMessage, value); }

        public ObservableCollection<Employee> Employees { get; set; }
        public ObservableCollection<Department> Departments { get; set; }
        public ObservableCollection<Position> Positions { get; set; }
        public ObservableCollection<TypeTransfer> TypeTransfers { get; set; }
        public ObservableCollection<OrderStatus> OrderStatuses { get; set; }

        private int? _selectedEmployeeId;
        public int? SelectedEmployeeId { get => _selectedEmployeeId; set => SetProperty(ref _selectedEmployeeId, value); }

        public ICommand SaveCommand { get; }

        public TransferEditViewModel(Transfer transfer, TransferService transferService, OrderService orderService,
                                     EmployeeService employeeService, DatabaseService lookupService, bool isNew)
        {
            _transfer = transfer ?? throw new ArgumentNullException(nameof(transfer));
            _transferService = transferService ?? throw new ArgumentNullException(nameof(transferService));
            _orderService = orderService ?? throw new ArgumentNullException(nameof(orderService));
            _employeeService = employeeService ?? throw new ArgumentNullException(nameof(employeeService));
            _lookupService = lookupService ?? throw new ArgumentNullException(nameof(lookupService));
            _isNew = isNew;

            Title = _isNew ? "Добавление перевода" : "Редактирование перевода";
            SaveCommand = new RelayCommand(Save, CanSave);

            InitializeCollections();
            LoadComboBoxCollections();

            if (_isNew)
            {
                RelatedOrder = new Order { OrderDate = DateTime.Today };
                Transfer.TransferDate = DateTime.Today;
            }
            else { LoadRelatedOrder(); }

            CanSave(null);
            (SaveCommand as RelayCommand)?.RaiseCanExecuteChanged();
        }

        private void InitializeCollections()
        {
            Employees = new ObservableCollection<Employee>();
            Departments = new ObservableCollection<Department>();
            Positions = new ObservableCollection<Position>();
            TypeTransfers = new ObservableCollection<TypeTransfer>();
            OrderStatuses = new ObservableCollection<OrderStatus>();
        }

        private void LoadComboBoxCollections()
        {
            try
            {
                var employees = _employeeService.GetEmployeesWithDetails();
                foreach (var emp in employees) Employees.Add(emp);

                var departments = _lookupService.GetDepartments();
                foreach (var dep in departments) Departments.Add(dep);

                var positions = _lookupService.GetPositions();
                foreach (var pos in positions) Positions.Add(pos);

                var types = _lookupService.GetTypeTransfers();
                foreach (var type in types) TypeTransfers.Add(type);

                var statuses = _lookupService.GetOrderStatuses();
                foreach (var status in statuses) OrderStatuses.Add(status);
            }
            catch (Exception ex) { MessageBox.Show($"Ошибка загрузки справочников: {ex.Message}"); }
        }

        private void LoadRelatedOrder()
        {
            if (Transfer?.ID_Order > 0)
            {
                try
                {
                    RelatedOrder = _orderService.GetOrderById(Transfer.ID_Order);
                    if (RelatedOrder == null) { MessageBox.Show($"Не найден приказ ID: {Transfer.ID_Order}"); RelatedOrder = new Order(); }
                    else { SelectedEmployeeId = RelatedOrder.ID_Employee; }
                }
                catch (Exception ex) { MessageBox.Show($"Ошибка загрузки приказа: {ex.Message}"); RelatedOrder = new Order(); }
            }
            else
            {
                if (!_isNew) MessageBox.Show("ID приказа некорректен.");
                RelatedOrder = new Order();
            }
        }

        private bool CanSave(object parameter)
        {
            ErrorMessage = null;
            var errors = new List<string>();

            if (RelatedOrder == null) errors.Add("Объект приказа не инициализирован.");
            else
            {
                if (SelectedEmployeeId == null || SelectedEmployeeId <= 0) errors.Add("Выберите сотрудника.");
                if (string.IsNullOrWhiteSpace(RelatedOrder.OrderNumber)) errors.Add("Номер приказа обязателен.");
                if (RelatedOrder.OrderDate == null) errors.Add("Дата приказа обязательна.");
                if (RelatedOrder.ID_OrderStatus == null || RelatedOrder.ID_OrderStatus <= 0) errors.Add("Статус приказа обязателен.");
            }

            if (Transfer == null) errors.Add("Объект перевода не инициализирован.");
            else
            {
                if (Transfer.TransferDate == default) errors.Add("Дата перевода обязательна.");
                if (Transfer.WhereFrom_ID_Department <= 0) errors.Add("Выберите отдел (откуда).");
                if (Transfer.Where_ID_Department <= 0) errors.Add("Выберите отдел (куда).");
                if (Transfer.ID_Position <= 0) errors.Add("Выберите новую должность.");
                if (Transfer.ID_TypeTransfer <= 0) errors.Add("Выберите тип перевода.");
                if (Transfer.Where_ID_Department == Transfer.WhereFrom_ID_Department) errors.Add("Отдел 'Откуда' и 'Куда' не могут совпадать.");
            }

            ErrorMessage = string.Join("\n", errors);
            OnPropertyChanged(nameof(ErrorMessage));
            return !errors.Any();
        }

        private void Save(object parameter)
        {
            if (!CanSave(null)) return;
            if (RelatedOrder == null || Transfer == null) { MessageBox.Show("Ошибка данных."); return; }

            try
            {
                int orderId = 0;
                bool operationSuccess = false;
                RelatedOrder.ID_Employee = SelectedEmployeeId;

                if (_isNew)
                {
                    orderId = _orderService.AddOrder(RelatedOrder);
                    if (orderId <= 0) { MessageBox.Show("Не удалось создать приказ."); return; }
                    Transfer.ID_Order = orderId;
                    operationSuccess = _transferService.AddTransfer(Transfer);
                    if (!operationSuccess) { MessageBox.Show("Не удалось сохранить перевод."); return; }
                }
                else 
                {
                    if (RelatedOrder.ID_Order <= 0 && Transfer.ID_Order > 0) RelatedOrder.ID_Order = Transfer.ID_Order;
                    else if (RelatedOrder.ID_Order <= 0) { MessageBox.Show("ID приказа не найден."); return; }
                    orderId = RelatedOrder.ID_Order;

                    bool orderUpdateSuccess = _orderService.UpdateOrder(RelatedOrder);
                    if (!orderUpdateSuccess) { MessageBox.Show("Не удалось обновить приказ."); return; }

                    if (Transfer.ID_Transfer <= 0) { MessageBox.Show("ID перевода не найден."); return; }
                    Transfer.ID_Order = orderId;
                    bool transferUpdateSuccess = _transferService.UpdateTransfer(Transfer);
                    if (!transferUpdateSuccess) { MessageBox.Show("Не удалось обновить перевод."); return; }
                    operationSuccess = true;
                }

                if (operationSuccess)
                {
                    bool? result = true;
                    RequestClose?.Invoke(this, result);
                }
            }
            catch (Exception ex) { MessageBox.Show($"Ошибка: {ex.Message}"); }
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
