using System.Windows;
using System.Windows.Controls;

namespace Sms.Debugger.Extensions;

public static class ListBoxBehavior
{
    public static readonly DependencyProperty AutoScrollProperty = DependencyProperty.RegisterAttached(
        "AutoScroll", typeof(bool), typeof(ListBoxBehavior), new PropertyMetadata(false, AutoScrollChanged));

    private static readonly DependencyProperty AutoScrollHandlerProperty = DependencyProperty.RegisterAttached(
        "AutoScrollHandler", typeof(AutoScrollHandler), typeof(ListBoxBehavior));

    public static bool GetAutoScroll(ListBox instance) => (bool)instance.GetValue(AutoScrollProperty);

    public static void SetAutoScroll(ListBox instance, bool value) => instance.SetValue(AutoScrollProperty, value);

    private static void AutoScrollChanged(DependencyObject target, DependencyPropertyChangedEventArgs e)
    {
        if (target is not ListBox listBox)
        {
            return;
        }
        listBox.Loaded -= Loaded;
        listBox.Unloaded -= Unloaded;
        Detach(listBox);
        if ((bool)e.NewValue)
        {
            listBox.Loaded += Loaded;
            listBox.Unloaded += Unloaded;
            if (listBox.IsLoaded)
            {
                Attach(listBox);
            }
        }
    }

    private static void Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is ListBox listBox && GetAutoScroll(listBox))
        {
            Attach(listBox);
        }
    }

    private static void Unloaded(object sender, RoutedEventArgs e)
    {
        if (sender is ListBox listBox)
        {
            Detach(listBox);
        }
    }

    private static void Attach(ListBox listBox)
    {
        if (listBox.GetValue(AutoScrollHandlerProperty) is null)
        {
            listBox.SetValue(AutoScrollHandlerProperty, new AutoScrollHandler(listBox));
        }
    }

    private static void Detach(ListBox listBox)
    {
        if (listBox.GetValue(AutoScrollHandlerProperty) is AutoScrollHandler handler)
        {
            handler.Dispose();
            listBox.ClearValue(AutoScrollHandlerProperty);
        }
    }
}
