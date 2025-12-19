using MeatFactoryWpfApp.DataAccess;
using MeatFactoryWpfApp.Infrastructure;
using MeatFactoryWpfApp.Models;
using System;
using System.Linq;
using System.Windows.Input;
using System.Windows.Media;

namespace MeatFactoryWpfApp.ViewModels
{
    public class EmployeeProfileViewModel : ObservableObject
    {
        private readonly WordExportService _wordService;
        public Employee Employee { get; }
        public EmployeeFullProfile Profile { get; }
        public string Title => $"Досье: {Employee.FullName}";

        // Статистика отпусков
        public int VacationDaysTaken { get; private set; }
        public int VacationDaysRemaining => Math.Max(0, 28 - VacationDaysTaken);
        public bool IsVacationAlertVisible => VacationDaysTaken < 28;
        public string VacationStatusText => IsVacationAlertVisible
            ? $"ВНИМАНИЕ: Нужно отгулять еще {VacationDaysRemaining} дн.!"
            : "Норма отпуска выполнена (28+ дн. за 2 года)";

        public Brush StatusColor => GetStatusBrush(Profile.CurrentStatus);
        public string ExperienceText => $"{Employee.WorkExperience} лет";

        public ICommand PrintContractCommand { get; }

        public EmployeeProfileViewModel(Employee employee, EmployeeStatusService statusService)
        {
            Employee = employee;
            Profile = statusService.GetEmployeeProfile(employee.ID_Employee);
            _wordService = new WordExportService(); // Инициализация сервиса

            CalculateVacationStats();

            PrintContractCommand = new RelayCommand(_ => GenerateContract());
        }

        private void CalculateVacationStats()
        {
            var twoYearsAgo = DateTime.Today.AddYears(-2);
            if (Profile.VacationHistory != null)
            {
                VacationDaysTaken = Profile.VacationHistory
                    .Where(v => v.StartDate >= twoYearsAgo)
                    .Sum(v => (v.EndDate - v.StartDate).Days + 1);
            }
        }

        private void GenerateContract()
        {
            _wordService.ExportLaborContract(Employee, Profile);
        }

        private Brush GetStatusBrush(string status)
        {
            if (string.IsNullOrEmpty(status)) return Brushes.Gray;
            if (status.Contains("Уволен")) return Brushes.Red;
            if (status.Contains("отпуске")) return Brushes.Orange;
            if (status.Contains("больничном")) return Brushes.MediumPurple;
            return Brushes.Green;
        }
    }
}