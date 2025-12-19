using System;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using MeatFactoryWpfApp.DataAccess;
using MeatFactoryWpfApp.Infrastructure;
using MeatFactoryWpfApp.Models;

namespace MeatFactoryWpfApp.ViewModels
{
    public class PositionEditViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService;
        private readonly bool _isNew;

        public event EventHandler<bool?> RequestClose;

        private Position _position;
        public Position Position
        {
            get => _position;
            set => SetProperty(ref _position, value);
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

        private string _salaryString;
        public string SalaryString
        {
            get => _salaryString;
            set
            {
                if (SetProperty(ref _salaryString, value))
                {
                    if (decimal.TryParse(value, NumberStyles.Currency, CultureInfo.CurrentCulture, out decimal salary) ||
                        decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out salary))
                    {
                        Position.Salary = salary;
                        // Очищаем ошибку только если она связана с парсингом
                        if (ErrorMessage != null && ErrorMessage.Contains("числовое значение"))
                        {
                            ErrorMessage = null;
                        }
                    }
                    else
                    {
                        ErrorMessage = "Введите корректное числовое значение для оклада.";
                    }
                    (SaveCommand as RelayCommand)?.RaiseCanExecuteChanged();
                }
            }
        }


        public ICommand SaveCommand { get; }

        public PositionEditViewModel(Position position, DatabaseService databaseService, bool isNew)
        {
            _position = position;
            _databaseService = databaseService;
            _isNew = isNew;
            // Используем InvariantCulture для согласованности
            _salaryString = _position.Salary.ToString(CultureInfo.InvariantCulture);

            Title = _isNew ? "Добавление должности" : "Редактирование должности";
            SaveCommand = new RelayCommand(Save, CanSave);
        }

        private bool CanSave(object parameter)
        {
            var errors = new System.Collections.Generic.List<string>();

            if (string.IsNullOrWhiteSpace(Position.Name_Position))
            {
                errors.Add("Поле \"Название должности\" не может быть пустым.");
            }

            if (!decimal.TryParse(SalaryString, NumberStyles.Any, CultureInfo.CurrentCulture, out decimal salary) &&
                !decimal.TryParse(SalaryString, NumberStyles.Any, CultureInfo.InvariantCulture, out salary))
            {
                errors.Add("Введите корректное числовое значение для оклада.");
            }
            else if (salary < 0)
            {
                errors.Add("Оклад не может быть отрицательным.");
            }
            else
            {
                Position.Salary = salary; // Обновляем модель
            }

            ErrorMessage = string.Join("\n", errors);
            return !errors.Any();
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
                    _databaseService.AddPosition(Position);
                }
                else
                {
                    _databaseService.UpdatePosition(Position);
                }

                // ИСПРАВЛЕНО: Добавлена эта строка, чтобы окно закрывалось
                RequestClose?.Invoke(this, true);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении должности: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                RequestClose?.Invoke(this, false);
            }
        }
    }
}