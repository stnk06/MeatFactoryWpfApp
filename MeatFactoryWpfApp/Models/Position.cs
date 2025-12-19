using System.ComponentModel;

namespace MeatFactoryWpfApp.Models
{
    public class Position
    {
        [DisplayName("№")]
        public int ID { get; set; }

        [DisplayName("Должность")]
        public string Name_Position { get; set; }

        [DisplayName("Оклад")]
        public decimal Salary { get; set; }
    }
}