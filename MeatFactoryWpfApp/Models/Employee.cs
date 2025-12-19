using System;
using System.ComponentModel;

namespace MeatFactoryWpfApp.Models
{
    public class Employee
    {
        [DisplayName("№ Сотрудника")]
        public int ID_Employee { get; set; }

        [DisplayName("Имя")]
        public string Name { get; set; }

        [DisplayName("Фамилия")]
        public string Surname { get; set; }

        [DisplayName("Отчество")]
        public string Patronymic { get; set; }

        [DisplayName("Дата рождения")]
        public DateTime DateOfBirth { get; set; }

        [DisplayName("Пол")]
        public string Gender { get; set; }

        [DisplayName("Телефон")]
        public string PhoneNumber { get; set; }

        [DisplayName("Email")]
        public string Email { get; set; }

        [DisplayName("Адрес")]
        public string ResidentialAddress { get; set; }

        [DisplayName("Стаж (лет)")]
        public int WorkExperience { get; set; }

        [DisplayName("Военный учет")]
        public int? MilitaryRegistration { get; set; }

        public int ID_Education { get; set; }

        [DisplayName("Образование")]
        public string EducationName { get; set; }

        public string FullName => $"{Surname} {Name} {Patronymic}".Trim();

        public Employee()
        {
            Name = string.Empty;
            Surname = string.Empty;
            Patronymic = string.Empty;
            Gender = "Мужской";
            PhoneNumber = string.Empty;
            Email = string.Empty;
            ResidentialAddress = string.Empty;
            EducationName = string.Empty;
            DateOfBirth = DateTime.Today.AddYears(-20);
        }
    }
}