using System;
using System.ComponentModel;

namespace MeatFactoryWpfApp.Models
{
    public class Vacation
    {
        [DisplayName("№ Записи")]
        public int ID_Vacation { get; set; }

        [DisplayName("Дата начала")]
        public DateTime StartDate { get; set; }

        [DisplayName("Дата окончания")]
        public DateTime EndDate { get; set; }

        public int ID_Order { get; set; }
        public int ID_TypeVacation { get; set; }

        [DisplayName("Сотрудник")]
        public string EmployeeFullName { get; set; }

        [DisplayName("Тип отпуска")]
        public string TypeVacationName { get; set; }

        [DisplayName("Приказ №")]
        public string OrderNumber { get; set; }
    }
}