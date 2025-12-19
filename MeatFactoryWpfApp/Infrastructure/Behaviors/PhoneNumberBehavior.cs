using System.Linq;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Xaml.Behaviors;

namespace MeatFactoryWpfApp.Infrastructure.Behaviors
{
    public class PhoneNumberBehavior : Behavior<TextBox>
    {
        protected override void OnAttached()
        {
            base.OnAttached();
            AssociatedObject.TextChanged += OnTextChanged;
            AssociatedObject.PreviewTextInput += OnPreviewTextInput;
        }

        protected override void OnDetaching()
        {
            AssociatedObject.TextChanged -= OnTextChanged;
            AssociatedObject.PreviewTextInput -= OnPreviewTextInput;
            base.OnDetaching();
        }

        private void OnPreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !char.IsDigit(e.Text, 0);
        }

        private void OnTextChanged(object sender, TextChangedEventArgs e)
        {
            var textBox = sender as TextBox;
            if (textBox == null) return;

            string text = textBox.Text;
            string digits = new string(text.Where(char.IsDigit).ToArray());

            if (digits.StartsWith("8")) digits = "7" + digits.Substring(1);
            if (digits.Length > 0 && !digits.StartsWith("7")) digits = "7" + digits;
            if (digits.Length > 11) digits = digits.Substring(0, 11);

            string formatted = "";
            if (digits.Length > 0) formatted = "+7";
            if (digits.Length > 1) formatted += " (" + digits.Substring(1, System.Math.Min(3, digits.Length - 1));
            if (digits.Length > 4) formatted += ") " + digits.Substring(4, System.Math.Min(3, digits.Length - 4));
            if (digits.Length > 7) formatted += "-" + digits.Substring(7, System.Math.Min(2, digits.Length - 7));
            if (digits.Length > 9) formatted += "-" + digits.Substring(9, System.Math.Min(2, digits.Length - 9));

            if (textBox.Text != formatted)
            {
                textBox.Text = formatted;
                textBox.CaretIndex = textBox.Text.Length;
            }
        }
    }
}