using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace MeatFactoryWpfApp.Infrastructure 
{
    public static class TextBlockHighlightBehavior
    {
        public static readonly DependencyProperty HighlightedRunsProperty =
            DependencyProperty.RegisterAttached(
                "HighlightedRuns",
                typeof(IEnumerable<Run>), 
                typeof(TextBlockHighlightBehavior),
                new PropertyMetadata(null, OnHighlightedRunsChanged));

        public static IEnumerable<Run> GetHighlightedRuns(DependencyObject obj)
        {
            return (IEnumerable<Run>)obj.GetValue(HighlightedRunsProperty);
        }

        public static void SetHighlightedRuns(DependencyObject obj, IEnumerable<Run> value)
        {
            obj.SetValue(HighlightedRunsProperty, value);
        }

        private static void OnHighlightedRunsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is TextBlock textBlock)
            {
                textBlock.Inlines.Clear();
                if (e.NewValue is IEnumerable<Run> runs)
                {
                    foreach (var run in runs)
                    {

                        textBlock.Inlines.Add(run);
                    }
                }
            }
        }
    }
}
