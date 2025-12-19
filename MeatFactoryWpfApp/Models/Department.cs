using System.ComponentModel;

namespace MeatFactoryWpfApp.Models
{
    public class Department
    {
        [DisplayName("№")]
        public int ID { get; set; }

        [DisplayName("Подразделение")]
        public string Name_Department { get; set; }
    }
}