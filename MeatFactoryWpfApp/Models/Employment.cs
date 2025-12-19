using System;
using System.ComponentModel;

namespace MeatFactoryWpfApp.Models
{
    public class Employment
    {
        [DisplayName("№ Записи")]
        public int ID_Employment { get; set; }

        [DisplayName("Дата трудоустройства")]
        public DateTime DateEmployment { get; set; }

        public int ID_Order { get; set; }

        public int ID_Department { get; set; }

        public int ID_Position { get; set; }

        [DisplayName("Приказ №")]
        public string OrderNumber { get; set; }

        [DisplayName("Сотрудник")]
        public string EmployeeFullName { get; set; }

        [DisplayName("Отдел")]
        public string DepartmentName { get; set; }

        [DisplayName("Должность")]
        public string PositionName { get; set; }
    }
}