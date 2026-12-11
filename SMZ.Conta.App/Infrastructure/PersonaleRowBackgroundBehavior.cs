using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using SMZ.Conta.App.Models;

namespace SMZ.Conta.App.Infrastructure;

public static class PersonaleRowBackgroundBehavior
{
    public static readonly DependencyProperty KeyPathProperty = DependencyProperty.RegisterAttached(
        "KeyPath", typeof(string), typeof(PersonaleRowBackgroundBehavior), new PropertyMetadata(null, OnKeyPathChanged));
    private static readonly DependencyProperty StateProperty = DependencyProperty.RegisterAttached(
        "State", typeof(State), typeof(PersonaleRowBackgroundBehavior));
    private static readonly DependencyPropertyKey IsBandedPropertyKey = DependencyProperty.RegisterAttachedReadOnly(
        "IsBanded", typeof(bool), typeof(PersonaleRowBackgroundBehavior), new PropertyMetadata(false));
    public static readonly DependencyProperty IsBandedProperty = IsBandedPropertyKey.DependencyProperty;
    private static readonly DependencyPropertyKey IsAlternatePropertyKey = DependencyProperty.RegisterAttachedReadOnly(
        "IsAlternate", typeof(bool), typeof(PersonaleRowBackgroundBehavior), new PropertyMetadata(false));
    public static readonly DependencyProperty IsAlternateProperty = IsAlternatePropertyKey.DependencyProperty;

    public static string? GetKeyPath(DependencyObject obj) => (string?)obj.GetValue(KeyPathProperty);
    public static void SetKeyPath(DependencyObject obj, string value) => obj.SetValue(KeyPathProperty, value);
    public static bool GetIsBanded(DependencyObject obj) => (bool)obj.GetValue(IsBandedProperty);
    public static bool GetIsAlternate(DependencyObject obj) => (bool)obj.GetValue(IsAlternateProperty);

    private static void OnKeyPathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not DataGrid grid) return;
        (grid.GetValue(StateProperty) as State)?.Dispose();
        grid.ClearValue(StateProperty);
        if (e.NewValue is string path && !string.IsNullOrWhiteSpace(path))
            grid.SetValue(StateProperty, new State(grid, path));
    }

    private sealed class State : IDisposable
    {
        private readonly DataGrid _grid;
        private readonly string _path;
        private readonly Dictionary<Type, PropertyDescriptor?> _properties = new();
        private readonly Dictionary<object, bool> _bands = new();
        private readonly HashSet<DataGridRow> _rows = new();
        private bool _active;
        private bool _pending;

        public State(DataGrid grid, string path)
        {
            _grid = grid;
            _path = path;
            grid.Loaded += OnLoaded;
            grid.Unloaded += OnUnloaded;
            if (grid.IsLoaded) Activate();
        }

        private object Key(object item)
        {
            var type = item.GetType();
            if (!_properties.TryGetValue(type, out var property))
                _properties[type] = property = TypeDescriptor.GetProperties(type)[_path];
            return property?.GetValue(item) ?? item;
        }

        private void OnLoaded(object sender, RoutedEventArgs e) => Activate();
        private void OnUnloaded(object sender, RoutedEventArgs e) => Deactivate();

        private void Activate()
        {
            if (_active) return;
            _active = true;
            _grid.LoadingRow += OnLoadingRow;
            _grid.UnloadingRow += OnUnloadingRow;
            ((INotifyCollectionChanged)_grid.Items).CollectionChanged += OnItemsChanged;
            // Some rows can already exist when a tab becomes visible again.
            foreach (var item in _grid.Items)
                if (_grid.ItemContainerGenerator.ContainerFromItem(item) is DataGridRow row) _rows.Add(row);
            Refresh();
        }

        private void Deactivate()
        {
            if (!_active) return;
            _active = false;
            _grid.LoadingRow -= OnLoadingRow;
            _grid.UnloadingRow -= OnUnloadingRow;
            ((INotifyCollectionChanged)_grid.Items).CollectionChanged -= OnItemsChanged;
            foreach (var row in _rows) Reset(row);
            _rows.Clear();
            _bands.Clear();
        }

        private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (_pending) return;
            _pending = true;
            _grid.Dispatcher.BeginInvoke(DispatcherPriority.DataBind, new Action(() =>
            {
                _pending = false;
                if (_active) Refresh();
            }));
        }

        private void Refresh()
        {
            _bands.Clear();
            var alternanza = new AlternanzaPersone<object>();
            foreach (var item in _grid.Items)
            {
                var key = Key(item);
                _bands[key] = alternanza.IsAlternata(key);
            }
            foreach (var row in _rows) Apply(row);
        }

        private void OnLoadingRow(object? sender, DataGridRowEventArgs e)
        {
            _rows.Add(e.Row);
            Apply(e.Row);
        }

        private void OnUnloadingRow(object? sender, DataGridRowEventArgs e)
        {
            _rows.Remove(e.Row);
            Reset(e.Row);
        }

        private void Apply(DataGridRow row)
        {
            var found = row.Item is not null && _bands.TryGetValue(Key(row.Item), out _);
            row.SetValue(IsBandedPropertyKey, found);
            row.SetValue(IsAlternatePropertyKey, found && _bands[Key(row.Item!)]);
        }

        private static void Reset(DataGridRow row)
        {
            row.ClearValue(IsBandedPropertyKey);
            row.ClearValue(IsAlternatePropertyKey);
        }

        public void Dispose()
        {
            Deactivate();
            _grid.Loaded -= OnLoaded;
            _grid.Unloaded -= OnUnloaded;
        }
    }
}
