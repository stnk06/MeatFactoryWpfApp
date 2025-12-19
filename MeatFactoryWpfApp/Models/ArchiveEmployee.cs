using System;
using System.ComponentModel;

namespace MeatFactoryWpfApp.Models
{
    public class ArchiveEmployee
    {
        public int Archive_ID { get; set; }
        public int Original_ID_Employee { get; set; }

        [DisplayName("Фамилия")]
        public string Surname { get; set; }

        [DisplayName("Имя")]
        public string Name { get; set; }

        [DisplayName("Отчество")]
        public string Patronymic { get; set; }

        [DisplayName("Дата архивации")]
        public DateTime ArchivedDate { get; set; }

        [DisplayName("ФИО")]
        public string FullName => $"{Surname} {Name} {Patronymic}".Trim();
    }

    public class ArchiveOrder
    {
        public string OrderNumber { get; set; }
        public DateTime? OrderDate { get; set; }
        public string Reason { get; set; }
        public DateTime ArchivedDate { get; set; }
    }
}