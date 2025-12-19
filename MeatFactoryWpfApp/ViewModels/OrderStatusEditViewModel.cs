using System;
using System.Windows;
using System.Windows.Input;
using MeatFactoryWpfApp.DataAccess;
using MeatFactoryWpfApp.Infrastructure;
using MeatFactoryWpfApp.Models;

namespace MeatFactoryWpfApp.ViewModels
{
    public class OrderStatusEditViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService;
        private readonly bool _isNew;

        public event EventHandler<bool?> RequestClose;

        private OrderStatus _orderStatus;
        public OrderStatus OrderStatus
        {
            get => _orderStatus;
            set => SetProperty(ref _orderStatus, value);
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

        public ICommand SaveCommand { get; }

        public OrderStatusEditViewModel(OrderStatus orderStatus, DatabaseService databaseService, bool isNew)
        {
            _orderStatus = orderStatus;
            _databaseService = databaseService;
            _isNew = isNew;

            Title = _isNew ? "Добавление статуса приказа" : "Редактирование статуса приказа";
            SaveCommand = new RelayCommand(Save, CanSave);
        }

        private bool CanSave(object parameter)
        {
            if (string.IsNullOrWhiteSpace(OrderStatus.OrderStatusName))
            {
                ErrorMessage = "Поле \"Статус приказа\" не может быть пустым.";
                return false;
            }
            ErrorMessage = null;
            return true;
        }

        private void Save(object parameter)
        {
            if (!CanSave(null))
            {
                return;
            }

            try
            {
                if (_isNew)
                {
                    _databaseService.AddOrderStatus(OrderStatus);
                }
                else
                {
                    _databaseService.UpdateOrderStatus(OrderStatus);
                }
                RequestClose?.Invoke(this, true);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                RequestClose?.Invoke(this, false);
            }
        }
    }
}