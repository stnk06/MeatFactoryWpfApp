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
    public class MedicalEditViewModel : ObservableObject
    {
        private readonly MedicalService _medicalService;
        private readonly OrderService _orderService;
        private readonly EmployeeService _employeeService;
        private readonly DatabaseService _lookupService;
        private readonly bool _isNew;

        public event EventHandler<bool?> RequestClose;

        private Medical _medical;
        public Medical Medical { get => _medical; set => SetProperty(ref _medical, value); }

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

        public ICommand SaveCommand { get; }

        public MedicalEditViewModel(Medical medical, MedicalService medicalService, OrderService orderService,
                                    EmployeeService employeeService, DatabaseService lookupService, bool isNew)
        {
            _medical = medical ?? throw new ArgumentNullException(nameof(medical));
            _medicalService = medicalService ?? throw new ArgumentNullException(nameof(medicalService));
            _orderService = orderService ?? throw new ArgumentNullException(nameof(orderService));
            _employeeService = employeeService ?? throw new ArgumentNullException(nameof(employeeService));
            _lookupService = lookupService ?? throw new ArgumentNullException(nameof(lookupService));
            _isNew = isNew;

            Title = _isNew ? "Добавление больничного" : "Редактирование больничного";
            SaveCommand = new RelayCommand(Save, CanSave);

            InitializeCollections();
            LoadComboBoxCollections();

            if (_isNew)
            {
                RelatedOrder = new Order { OrderDate = DateTime.Today };
                // ИЗМЕНЕНО: Устанавливаем корректные даты по умолчанию для новой записи
                Medical.StartDate = DateTime.Today;
                Medical.EndDate = DateTime.Today.AddDays(1); // Гарантируем, что EndDate > StartDate
            }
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
            if (Medical?.ID_Order > 0)
            {
                try
                {
                    RelatedOrder = _orderService.GetOrderById(Medical.ID_Order);
                    if (RelatedOrder == null) { MessageBox.Show($"Не найден приказ ID: {Medical.ID_Order}"); RelatedOrder = new Order(); }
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

            if (Medical == null) errors.Add("Объект больничного не инициализирован.");
            else
            {
                if (Medical.StartDate == default) errors.Add("Дата начала обязательна.");
                if (Medical.EndDate == default) errors.Add("Дата окончания обязательна.");

                // ИЗМЕНЕНО: Проверка валидации диапазона дат
                if (Medical.StartDate.Date >= Medical.EndDate.Date)
                    errors.Add("Дата окончания должна быть позже даты начала.");

                if (string.IsNullOrWhiteSpace(Medical.Document)) errors.Add("Документ (номер/название) обязателен.");
            }

            ErrorMessage = string.Join("\n", errors);
            OnPropertyChanged(nameof(ErrorMessage));
            return !errors.Any();
        }

        private void Save(object parameter)
        {
            if (!CanSave(null)) return;
            if (RelatedOrder == null || Medical == null) { MessageBox.Show("Ошибка данных."); return; }

            try
            {
                int orderId = 0;
                bool operationSuccess = false;
                RelatedOrder.ID_Employee = SelectedEmployeeId;
                RelatedOrder.Reason = $"Больничный лист {Medical.Document} ({Medical.StartDate:dd.MM.yyyy} - {Medical.EndDate:dd.MM.yyyy})"; // Авто-причина

                if (_isNew)
                {
                    orderId = _orderService.AddOrder(RelatedOrder);
                    if (orderId <= 0) { MessageBox.Show("Не удалось создать приказ."); return; }
                    Medical.ID_Order = orderId;
                    operationSuccess = _medicalService.AddMedical(Medical);
                    if (!operationSuccess) { MessageBox.Show("Не удалось сохранить больничный."); return; }
                }
                else
                {
                    if (RelatedOrder.ID_Order <= 0 && Medical.ID_Order > 0) RelatedOrder.ID_Order = Medical.ID_Order;
                    else if (RelatedOrder.ID_Order <= 0) { MessageBox.Show("ID приказа не найден."); return; }
                    orderId = RelatedOrder.ID_Order;

                    bool orderUpdateSuccess = _orderService.UpdateOrder(RelatedOrder);
                    if (!orderUpdateSuccess) { MessageBox.Show("Не удалось обновить приказ."); return; }

                    if (Medical.ID_Medical <= 0) { MessageBox.Show("ID больничного не найден."); return; }
                    Medical.ID_Order = orderId;
                    bool medicalUpdateSuccess = _medicalService.UpdateMedical(Medical);
                    if (!medicalUpdateSuccess) { MessageBox.Show("Не удалось обновить больничный."); return; }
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
