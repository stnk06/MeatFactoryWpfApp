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
    public class PositionsViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService;

        private ObservableCollection<Position> _positions;
        public ObservableCollection<Position> Positions
        {
            get => _positions;
            set => SetProperty(ref _positions, value);
        }

        private Position _selectedPosition;
        public Position SelectedPosition
        {
            get => _selectedPosition;
            set => SetProperty(ref _selectedPosition, value);
        }

        public ICommand AddCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand DeleteCommand { get; }

        public PositionsViewModel(DatabaseService databaseService)
        {
            _databaseService = databaseService ?? throw new ArgumentNullException(nameof(databaseService));
            LoadPositions();

            AddCommand = new RelayCommand(AddPosition);
            EditCommand = new RelayCommand(EditPosition, CanExecuteEditDelete);
            DeleteCommand = new RelayCommand(DeletePosition, CanExecuteEditDelete);
        }

        private void LoadPositions()
        {
            try
            {
                Positions = new ObservableCollection<Position>(_databaseService.GetPositions());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки должностей: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Positions = new ObservableCollection<Position>();
            }
        }

        private void AddPosition(object parameter)
        {
            var newPosition = new Position();
            var viewModel = new PositionEditViewModel(newPosition, _databaseService, true);
            var window = new PositionEditWindow(viewModel);

            if (window.ShowDialog() == true)
            {
                LoadPositions(); 
            }
        }

        private void EditPosition(object parameter)
        {
            if (SelectedPosition == null) return;

            var positionToEdit = new Position
            {
                ID = SelectedPosition.ID,
                Name_Position = SelectedPosition.Name_Position,
                Salary = SelectedPosition.Salary
            };

            var viewModel = new PositionEditViewModel(positionToEdit, _databaseService, false);
            var window = new PositionEditWindow(viewModel);

            if (window.ShowDialog() == true)
            {
                LoadPositions();
            }
        }

        private void DeletePosition(object parameter)
        {
            if (SelectedPosition == null) return;

            bool isInUse = false;
            try
            {
                isInUse = _databaseService.IsPositionInUse(SelectedPosition.ID);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при проверке использования должности: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (isInUse)
            {
                MessageBox.Show($"Должность '{SelectedPosition.Name_Position}' не может быть удалена, так как она используется в записях о трудоустройстве или переводах.",
                               "Удаление невозможно", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string confirmText = $"Вы уверены, что хотите удалить должность: {SelectedPosition.Name_Position}?";
            if (MessageBox.Show(confirmText, "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    _databaseService.DeletePosition(SelectedPosition.ID);
                    LoadPositions();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при удалении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }


        private bool CanExecuteEditDelete(object parameter)
        {
            return SelectedPosition != null;
        }
    }
}

