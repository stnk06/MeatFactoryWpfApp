using MeatFactoryWpfApp.DataAccess;
using MeatFactoryWpfApp.Infrastructure;
using MeatFactoryWpfApp.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace MeatFactoryWpfApp.ViewModels
{
    public class EncouragementEditViewModel : ObservableObject
    {
        private readonly EncouragementService _encouragementService;
        private readonly OrderService _orderService;
        private readonly EmployeeService _employeeService;
        private readonly DatabaseService _lookupService;
        private readonly bool _isNew;

        public event EventHandler<bool?> RequestClose;

        private Encouragement _encouragement;
        public Encouragement Encouragement { get => _encouragement; set => SetProperty(ref _encouragement, value); }

        private Order _relatedOrder;
        public Order RelatedOrder { get => _relatedOrder; set => SetProperty(ref _relatedOrder, value); }

        private string _title;
        public string Title { get => _title; set => SetProperty(ref _title, value); }

        private string _errorMessage;
        public string ErrorMessage { get => _errorMessage; set => SetProperty(ref _errorMessage, value); }

        public ObservableCollection<Employee> Employees { get; set; }
        public ObservableCollection<TypeEncouragement> TypeEncouragements { get; set; }
        public ObservableCollection<OrderStatus> OrderStatuses { get; set; }

        private int? _selectedEmployeeId;
        public int? SelectedEmployeeId { get => _selectedEmployeeId; set => SetProperty(ref _selectedEmployeeId, value); }

        private string _sumString;
        public string SumString
        {
            get => _sumString;
            set
            {
                if (SetProperty(ref _sumString, value))
                {
                    if (decimal.TryParse(value, NumberStyles.Currency, CultureInfo.CurrentCulture, out decimal sum) ||
                        decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out sum))
                    {
                        Encouragement.Sum = sum;
                        ErrorMessage = null; 
                    }
                    else
                    {
                        ErrorMessage = "Введите корректную сумму.";
                    }
                    (SaveCommand as RelayCommand)?.RaiseCanExecuteChanged();
                }
            }
        }

        public ICommand SaveCommand { get; }

        public EncouragementEditViewModel(Encouragement encouragement, EncouragementService encouragementService, OrderService orderService,
                                          EmployeeService employeeService, DatabaseService lookupService, bool isNew)
        {
            _encouragement = encouragement ?? throw new ArgumentNullException(nameof(encouragement));
            _encouragementService = encouragementService ?? throw new ArgumentNullException(nameof(encouragementService));
            _orderService = orderService ?? throw new ArgumentNullException(nameof(orderService));
            _employeeService = employeeService ?? throw new ArgumentNullException(nameof(employeeService));
            _lookupService = lookupService ?? throw new ArgumentNullException(nameof(lookupService));
            _isNew = isNew;

            _sumString = _encouragement.Sum.ToString(CultureInfo.CurrentCulture);

            Title = _isNew ? "Добавление поощрения" : "Редактирование поощрения";
            SaveCommand = new RelayCommand(Save, CanSave);

            InitializeCollections();
            LoadComboBoxCollections();

            if (_isNew) { RelatedOrder = new Order { OrderDate = DateTime.Today }; }
            else { LoadRelatedOrder(); }

            CanSave(null);
            (SaveCommand as RelayCommand)?.RaiseCanExecuteChanged();
        }

        private void InitializeCollections()
        {
            Employees = new ObservableCollection<Employee>();
            TypeEncouragements = new ObservableCollection<TypeEncouragement>();
            OrderStatuses = new ObservableCollection<OrderStatus>();
        }

        private void LoadComboBoxCollections()
        {
            try
            {
                var employees = _employeeService.GetEmployeesWithDetails();
                foreach (var emp in employees) Employees.Add(emp);
                var types = _lookupService.GetTypeEncouragements();
                foreach (var type in types) TypeEncouragements.Add(type);
                var statuses = _lookupService.GetOrderStatuses();
                foreach (var status in statuses) OrderStatuses.Add(status);
            }
            catch (Exception ex) { MessageBox.Show($"Ошибка загрузки справочников: {ex.Message}"); }
        }

        private void LoadRelatedOrder()
        {
            if (Encouragement?.ID_Order > 0)
            {
                try
                {
                    RelatedOrder = _orderService.GetOrderById(Encouragement.ID_Order);
                    if (RelatedOrder == null) { MessageBox.Show($"Не найден приказ ID: {Encouragement.ID_Order}"); RelatedOrder = new Order(); }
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

            if (Encouragement == null) errors.Add("Объект поощрения не инициализирован.");
            else
            {
                if (Encouragement.DateOfIssue == default) errors.Add("Дата выдачи обязательна.");
                if (Encouragement.ID_TypeEncouragement <= 0) errors.Add("Выберите тип поощрения.");

                if (!decimal.TryParse(SumString, NumberStyles.Any, CultureInfo.CurrentCulture, out decimal sum) &&
                    !decimal.TryParse(SumString, NumberStyles.Any, CultureInfo.InvariantCulture, out sum))
                {
                    errors.Add("Введите корректную сумму.");
                }
                else if (sum < 0)
                {
                    errors.Add("Сумма не может быть отрицательной.");
                }
                else
                {
                    Encouragement.Sum = sum;
                }
            }

            ErrorMessage = string.Join("\n", errors);
            OnPropertyChanged(nameof(ErrorMessage));
            return !errors.Any();
        }

        private void Save(object parameter)
        {
            if (!CanSave(null)) return;
            if (RelatedOrder == null || Encouragement == null) { MessageBox.Show("Ошибка данных."); return; }

            try
            {
                int orderId = 0;
                bool operationSuccess = false;
                RelatedOrder.ID_Employee = SelectedEmployeeId;
                RelatedOrder.Reason = $"Поощрение {Encouragement.Sum:C} ({Encouragement.DateOfIssue:dd.MM.yyyy})";

                if (_isNew)
                {
                    orderId = _orderService.AddOrder(RelatedOrder);
                    if (orderId <= 0) { MessageBox.Show("Не удалось создать приказ."); return; }
                    Encouragement.ID_Order = orderId;
                    operationSuccess = _encouragementService.AddEncouragement(Encouragement);
                    if (!operationSuccess) { MessageBox.Show("Не удалось сохранить поощрение."); return; }
                }
                else
                {
                    if (RelatedOrder.ID_Order <= 0 && Encouragement.ID_Order > 0) RelatedOrder.ID_Order = Encouragement.ID_Order;
                    else if (RelatedOrder.ID_Order <= 0) { MessageBox.Show("ID приказа не найден."); return; }
                    orderId = RelatedOrder.ID_Order;

                    bool orderUpdateSuccess = _orderService.UpdateOrder(RelatedOrder);
                    if (!orderUpdateSuccess) { MessageBox.Show("Не удалось обновить приказ."); return; }

                    if (Encouragement.ID_Encouragement <= 0) { MessageBox.Show("ID поощрения не найден."); return; }
                    Encouragement.ID_Order = orderId;
                    bool encouragementUpdateSuccess = _encouragementService.UpdateEncouragement(Encouragement);
                    if (!encouragementUpdateSuccess) { MessageBox.Show("Не удалось обновить поощрение."); return; }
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