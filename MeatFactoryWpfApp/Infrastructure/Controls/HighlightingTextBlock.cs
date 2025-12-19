using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace MeatFactoryWpfApp.Infrastructure.Controls
{
    public class HighlightingTextBlock : TextBlock
    {
        public static readonly DependencyProperty FullTextProperty =
            DependencyProperty.Register(nameof(FullText), typeof(string), typeof(HighlightingTextBlock),
                                        new PropertyMetadata(string.Empty, OnTextChanged));

        public static readonly DependencyProperty HighlightTextProperty =
            DependencyProperty.Register(nameof(HighlightText), typeof(string), typeof(HighlightingTextBlock),
                                        new PropertyMetadata(string.Empty, OnTextChanged));

        public string FullText
        {
            get { return (string)GetValue(FullTextProperty); }
            set { SetValue(FullTextProperty, value); }
        }

        public string HighlightText
        {
            get { return (string)GetValue(HighlightTextProperty); }
            set { SetValue(HighlightTextProperty, value); }
        }

        private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is HighlightingTextBlock textBlock)
            {
                textBlock.UpdateInlines();
            }
        }

        private void UpdateInlines()
        {
            string fullText = FullText ?? string.Empty;
            string highlightText = HighlightText ?? string.Empty;

            Inlines.Clear();

            if (string.IsNullOrEmpty(highlightText) || string.IsNullOrEmpty(fullText) || fullText.Length < highlightText.Length)
            {
                Inlines.Add(new Run(fullText));
                return;
            }

            int currentIndex = 0;
            int foundIndex;

            while (currentIndex < fullText.Length &&
                   (foundIndex = fullText.IndexOf(highlightText, currentIndex, System.StringComparison.OrdinalIgnoreCase)) != -1)
            {
                if (foundIndex > currentIndex)
                {
                    Inlines.Add(new Run(fullText.Substring(currentIndex, foundIndex - currentIndex)));
                }

                Inlines.Add(new Run(fullText.Substring(foundIndex, highlightText.Length))
                {
                    Background = Brushes.Yellow,
                    Foreground = Brushes.Black 
                });

                currentIndex = foundIndex + highlightText.Length;
            }

            if (currentIndex < fullText.Length)
            {
                Inlines.Add(new Run(fullText.Substring(currentIndex)));
            }
        }
    }
}
