using System;
using System.ComponentModel;

namespace MeatFactoryWpfApp.Models
{
    public class Transfer
    {
        [DisplayName("№ Перевода")]
        public int ID_Transfer { get; set; }

        [DisplayName("Дата перевода")]
        public DateTime TransferDate { get; set; }

        public int Where_ID_Department { get; set; }
        public int WhereFrom_ID_Department { get; set; }
        public int ID_TypeTransfer { get; set; }
        public int ID_Order { get; set; }
        public int ID_Position { get; set; }

        [DisplayName("Сотрудник")]
        public string EmployeeFullName { get; set; }

        [DisplayName("Отдел (Куда)")]
        public string ToDepartmentName { get; set; }

        [DisplayName("Отдел (Откуда)")]
        public string FromDepartmentName { get; set; }

        [DisplayName("Тип перевода")]
        public string TypeTransferName { get; set; }

        [DisplayName("Новая должность")]
        public string NewPositionName { get; set; }

        [DisplayName("Приказ №")]
        public string OrderNumber { get; set; }
    }
}