using System;
using System.ComponentModel;

namespace MeatFactoryWpfApp.Models
{
    public class Encouragement
    {
        [DisplayName("№ Записи")]
        public int ID_Encouragement { get; set; }

        [DisplayName("Дата выдачи")]
        public DateTime DateOfIssue { get; set; }

        [DisplayName("Сумма")]
        public decimal Sum { get; set; }

        public int ID_Order { get; set; }
        public int ID_TypeEncouragement { get; set; }

        [DisplayName("Сотрудник")]
        public string EmployeeFullName { get; set; }

        [DisplayName("Тип поощрения")]
        public string TypeEncouragementName { get; set; }

        [DisplayName("Приказ №")]
        public string OrderNumber { get; set; }
    }
}