using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using MeatFactoryWpfApp.DataAccess;
using MeatFactoryWpfApp.Infrastructure;
using MeatFactoryWpfApp.Models;
using MeatFactoryWpfApp.Views;
using Microsoft.Data.SqlClient;

namespace MeatFactoryWpfApp.ViewModels
{
    public class OrderStatusViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService;

        private ObservableCollection<OrderStatus> _orderStatuses;
        public ObservableCollection<OrderStatus> OrderStatuses
        {
            get => _orderStatuses;
            set => SetProperty(ref _orderStatuses, value);
        }

        private OrderStatus _selectedOrderStatus;
        public OrderStatus SelectedOrderStatus
        {
            get => _selectedOrderStatus;
            set => SetProperty(ref _selectedOrderStatus, value);
        }

        public ICommand AddCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand DeleteCommand { get; }

        public OrderStatusViewModel(DatabaseService databaseService)
        {
            _databaseService = databaseService ?? throw new ArgumentNullException(nameof(databaseService));
            LoadOrderStatuses();

            AddCommand = new RelayCommand(AddOrderStatus);
            EditCommand = new RelayCommand(EditOrderStatus, CanExecuteEditDelete);
            DeleteCommand = new RelayCommand(DeleteOrderStatus, CanExecuteEditDelete);
        }

        private void LoadOrderStatuses()
        {
            try
            {
                OrderStatuses = new ObservableCollection<OrderStatus>(_databaseService.GetOrderStatuses());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки статусов приказов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                OrderStatuses = new ObservableCollection<OrderStatus>();
            }
        }

        private void AddOrderStatus(object parameter)
        {
            var newStatus = new OrderStatus();
            var viewModel = new OrderStatusEditViewModel(newStatus, _databaseService, true);
            var window = new OrderStatusEditWindow(viewModel);

            if (window.ShowDialog() == true)
            {
                LoadOrderStatuses();
            }
        }

        private void EditOrderStatus(object parameter)
        {
            if (SelectedOrderStatus == null) return;

            var statusToEdit = new OrderStatus
            {
                ID_OrderStatus = SelectedOrderStatus.ID_OrderStatus,
                OrderStatusName = SelectedOrderStatus.OrderStatusName
            };

            var viewModel = new OrderStatusEditViewModel(statusToEdit, _databaseService, false);
            var window = new OrderStatusEditWindow(viewModel);

            if (window.ShowDialog() == true)
            {
                LoadOrderStatuses(); 
            }
        }

        private void DeleteOrderStatus(object parameter)
        {
            if (SelectedOrderStatus == null) return;

            bool isInUse = false;
            try
            {
                isInUse = _databaseService.IsOrderStatusInUse(SelectedOrderStatus.ID_OrderStatus);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при проверке использования статуса приказа: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (isInUse)
            {
                MessageBox.Show($"Статус приказа '{SelectedOrderStatus.OrderStatusName}' не может быть удален, так как он используется.",
                               "Удаление невозможно", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string confirmText = $"Вы уверены, что хотите удалить статус приказа: {SelectedOrderStatus.OrderStatusName}?";
            if (MessageBox.Show(confirmText, "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    _databaseService.DeleteOrderStatus(SelectedOrderStatus.ID_OrderStatus);
                    LoadOrderStatuses(); 
                }
                catch (Exception ex) 
                {
                    MessageBox.Show($"Ошибка при удалении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }


        private bool CanExecuteEditDelete(object parameter)
        {
            return SelectedOrderStatus != null;
        }
    }
}