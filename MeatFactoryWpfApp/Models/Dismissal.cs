using System;
using System.ComponentModel;

namespace MeatFactoryWpfApp.Models
{
    public class Dismissal
    {
        [DisplayName("№ Записи")]
        public int ID_Dismissal { get; set; }

        [DisplayName("Дата увольнения")]
        public DateTime DateDismissal { get; set; }

        [DisplayName("Компенсация")]
        public decimal Compensation { get; set; }

        public int ID_Order { get; set; }

        [DisplayName("Сотрудник")]
        public string EmployeeFullName { get; set; }

        [DisplayName("Приказ №")]
        public string OrderNumber { get; set; }
    }
}