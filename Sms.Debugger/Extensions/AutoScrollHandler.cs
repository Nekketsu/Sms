using System.Collections;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace Sms.Debugger.Extensions;

/// <summary>Tracks an ItemsSource and detaches its notifications when disposed.</summary>
public sealed class AutoScrollHandler : DependencyObject, IDisposable
{
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource), typeof(IEnumerable), typeof(AutoScrollHandler),
        new PropertyMetadata(null, ItemsSourcePropertyChanged));

    private readonly ListBox _target;
    private INotifyCollectionChanged? _collection;
    private bool _disposed;

    public AutoScrollHandler(ListBox target)
    {
        _target = target ?? throw new ArgumentNullException(nameof(target));
        BindingOperations.SetBinding(this, ItemsSourceProperty,
            new Binding(nameof(ListBox.ItemsSource)) { Source = _target });
    }

    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }
        _disposed = true;
        SetCollection(null);
        BindingOperations.ClearBinding(this, ItemsSourceProperty);
    }

    private static void ItemsSourcePropertyChanged(DependencyObject target, DependencyPropertyChangedEventArgs e)
    {
        var handler = (AutoScrollHandler)target;
        if (!handler._disposed)
        {
            handler.SetCollection(e.NewValue as INotifyCollectionChanged);
            handler.ScrollToLastItem();
        }
    }

    private void SetCollection(INotifyCollectionChanged? collection)
    {
        if (_collection is not null)
        {
            _collection.CollectionChanged -= CollectionChanged;
        }
        _collection = collection;
        if (_collection is not null)
        {
            _collection.CollectionChanged += CollectionChanged;
        }
    }

    private void CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action is NotifyCollectionChangedAction.Add or NotifyCollectionChangedAction.Reset)
        {
            ScrollToLastItem();
        }
    }

    private void ScrollToLastItem()
    {
        if (!_disposed && _target.Items.Count > 0)
        {
            _target.ScrollIntoView(_target.Items[_target.Items.Count - 1]);
        }
    }
}
