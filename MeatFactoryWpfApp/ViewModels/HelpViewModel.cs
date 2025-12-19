using MeatFactoryWpfApp.Infrastructure;

namespace MeatFactoryWpfApp.ViewModels
{
    public class HelpViewModel : ObservableObject
    {
        public string Title { get; } = "Руководство пользователя";

        public HelpViewModel()
        {
        }
    }
}