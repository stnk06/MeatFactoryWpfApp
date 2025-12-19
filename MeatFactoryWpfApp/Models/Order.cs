using System;
using System.ComponentModel;

namespace MeatFactoryWpfApp.Models
{
    public class Order
    {
        public int ID_Order { get; set; }

        [DisplayName("Номер приказа")]
        public string OrderNumber { get; set; }

        [DisplayName("Дата приказа")]
        public DateTime? OrderDate { get; set; }

        [DisplayName("Причина")]
        public string Reason { get; set; }
        public int? ID_Employee { get; set; }
        public int? ID_OrderStatus { get; set; }

        [DisplayName("Сотрудник")]
        public string EmployeeFullName { get; set; }

        [DisplayName("Статус")]
        public string OrderStatusName { get; set; }

        public Order()
        {
            OrderNumber = string.Empty;
            Reason = string.Empty;
            EmployeeFullName = string.Empty;
            OrderStatusName = string.Empty;
        }
    }
}