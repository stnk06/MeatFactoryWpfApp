using System;
using System.ComponentModel;
namespace MeatFactoryWpfApp.Models
{
    public class Medical
    {
        [DisplayName("№ Записи")]
        public int ID_Medical { get; set; }

        [DisplayName("Дата начала")]
        public DateTime StartDate { get; set; }

        [DisplayName("Дата окончания")]
        public DateTime EndDate { get; set; }

        [DisplayName("Документ")]
        public string Document { get; set; }

        public int ID_Order { get; set; }

        [DisplayName("Сотрудник")]
        public string EmployeeFullName { get; set; }

        [DisplayName("Приказ №")]
        public string OrderNumber { get; set; }
    }
}