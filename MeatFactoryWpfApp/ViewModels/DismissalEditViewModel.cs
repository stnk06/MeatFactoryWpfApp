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
    public class DismissalEditViewModel : ObservableObject
    {
        private readonly DismissalService _dismissalService;
        private readonly OrderService _orderService;
        private readonly EmployeeService _employeeService;
        private readonly DatabaseService _lookupService;
        private readonly bool _isNew;

        public event EventHandler<bool?> RequestClose;

        private Dismissal _dismissal;
        public Dismissal Dismissal { get => _dismissal; set => SetProperty(ref _dismissal, value); }

        private Order _relatedOrder;
        public Order RelatedOrder { get => _relatedOrder; set => SetProperty(ref _relatedOrder, value); }

        private string _title;
        public string Title { get => _title; set => SetProperty(ref _title, value); }

        private string _errorMessage;
        public string ErrorMessage { get => _errorMessage; set => SetProperty(ref _errorMessage, value); }

        public ObservableCollection<Employee> Employees { get; set; }
        public ObservableCollection<OrderStatus> OrderStatuses { get; set; }

        private int? _selectedEmployeeId;
        public int? SelectedEmployeeId { get => _selectedEmployeeId; set => SetProperty(ref _selectedEmployeeId, value); }

        private string _compensationString;
        public string CompensationString
        {
            get => _compensationString;
            set
            {
                if (SetProperty(ref _compensationString, value))
                {
                    if (decimal.TryParse(value, NumberStyles.Currency, CultureInfo.CurrentCulture, out decimal comp) ||
                        decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out comp))
                    {
                        Dismissal.Compensation = comp;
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

        public DismissalEditViewModel(Dismissal dismissal, DismissalService dismissalService, OrderService orderService,
                                      EmployeeService employeeService, DatabaseService lookupService, bool isNew)
        {
            _dismissal = dismissal ?? throw new ArgumentNullException(nameof(dismissal));
            _dismissalService = dismissalService ?? throw new ArgumentNullException(nameof(dismissalService));
            _orderService = orderService ?? throw new ArgumentNullException(nameof(orderService));
            _employeeService = employeeService ?? throw new ArgumentNullException(nameof(employeeService));
            _lookupService = lookupService ?? throw new ArgumentNullException(nameof(lookupService));
            _isNew = isNew;

            _compensationString = _dismissal.Compensation.ToString(CultureInfo.CurrentCulture);

            Title = _isNew ? "Оформление увольнения" : "Редактирование увольнения";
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
            OrderStatuses = new ObservableCollection<OrderStatus>();
        }

        private void LoadComboBoxCollections()
        {
            try
            {
                var employees = _employeeService.GetEmployeesWithDetails();
                foreach (var emp in employees) Employees.Add(emp);
                var statuses = _lookupService.GetOrderStatuses();
                foreach (var status in statuses) OrderStatuses.Add(status);
            }
            catch (Exception ex) { MessageBox.Show($"Ошибка загрузки справочников: {ex.Message}"); }
        }

        private void LoadRelatedOrder()
        {
            if (Dismissal?.ID_Order > 0)
            {
                try
                {
                    RelatedOrder = _orderService.GetOrderById(Dismissal.ID_Order);
                    if (RelatedOrder == null) { MessageBox.Show($"Не найден приказ ID: {Dismissal.ID_Order}"); RelatedOrder = new Order(); }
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

            if (Dismissal == null) errors.Add("Объект увольнения не инициализирован.");
            else
            {
                if (Dismissal.DateDismissal == default) errors.Add("Дата увольнения обязательна.");
                if (Dismissal.DateDismissal.Date < RelatedOrder?.OrderDate?.Date) errors.Add("Дата увольнения не может быть раньше даты приказа.");

                if (!decimal.TryParse(CompensationString, NumberStyles.Any, CultureInfo.CurrentCulture, out decimal comp) &&
                    !decimal.TryParse(CompensationString, NumberStyles.Any, CultureInfo.InvariantCulture, out comp))
                {
                    errors.Add("Введите корректную сумму компенсации.");
                }
                else if (comp < 0)
                {
                    errors.Add("Компенсация не может быть отрицательной.");
                }
                else
                {
                    Dismissal.Compensation = comp;
                }
            }

            ErrorMessage = string.Join("\n", errors);
            OnPropertyChanged(nameof(ErrorMessage));
            return !errors.Any();
        }

        private void Save(object parameter)
        {
            if (!CanSave(null)) return;
            if (RelatedOrder == null || Dismissal == null) { MessageBox.Show("Ошибка данных."); return; }

            try
            {
                int orderId = 0;
                bool operationSuccess = false;
                RelatedOrder.ID_Employee = SelectedEmployeeId;
                RelatedOrder.Reason = $"Увольнение сотрудника ({Dismissal.DateDismissal:dd.MM.yyyy})";

                if (_isNew)
                {
                    orderId = _orderService.AddOrder(RelatedOrder);
                    if (orderId <= 0) { MessageBox.Show("Не удалось создать приказ."); return; }
                    Dismissal.ID_Order = orderId;
                    operationSuccess = _dismissalService.AddDismissal(Dismissal);
                    if (!operationSuccess) { MessageBox.Show("Не удалось сохранить увольнение."); return; }
                }
                else // Editing
                {
                    if (RelatedOrder.ID_Order <= 0 && Dismissal.ID_Order > 0) RelatedOrder.ID_Order = Dismissal.ID_Order;
                    else if (RelatedOrder.ID_Order <= 0) { MessageBox.Show("ID приказа не найден."); return; }
                    orderId = RelatedOrder.ID_Order;

                    bool orderUpdateSuccess = _orderService.UpdateOrder(RelatedOrder);
                    if (!orderUpdateSuccess) { MessageBox.Show("Не удалось обновить приказ."); return; }

                    if (Dismissal.ID_Dismissal <= 0) { MessageBox.Show("ID увольнения не найден."); return; }
                    Dismissal.ID_Order = orderId;
                    bool dismissalUpdateSuccess = _dismissalService.UpdateDismissal(Dismissal);
                    if (!dismissalUpdateSuccess) { MessageBox.Show("Не удалось обновить увольнение."); return; }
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
