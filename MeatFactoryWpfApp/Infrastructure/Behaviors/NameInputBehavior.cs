using System.Linq;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Xaml.Behaviors;

namespace MeatFactoryWpfApp.Infrastructure.Behaviors
{
    public class NameInputBehavior : Behavior<TextBox>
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
            e.Handled = !e.Text.All(c => char.IsLetter(c) || c == '-');
        }

        private void OnTextChanged(object sender, TextChangedEventArgs e)
        {
            var textBox = sender as TextBox;
            if (textBox == null || string.IsNullOrEmpty(textBox.Text)) return;

            int caretIndex = textBox.CaretIndex;
            string text = textBox.Text;
            char[] chars = text.ToCharArray();

            if (chars.Length > 0 && char.IsLower(chars[0]))
            {
                chars[0] = char.ToUpper(chars[0]);
                textBox.Text = new string(chars);
                textBox.CaretIndex = caretIndex;
            }
        }
    }
}