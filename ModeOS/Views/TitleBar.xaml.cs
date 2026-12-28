using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ModeOS.Views
{
    /// <summary>
    /// Shared custom title bar used by every ModeOS window.
    /// </summary>
    public partial class TitleBar : UserControl
    {
        public static readonly DependencyProperty TitleProperty =
            DependencyProperty.Register(nameof(Title), typeof(string), typeof(TitleBar), new PropertyMetadata("ModeOS"));

        public static readonly DependencyProperty ShowMinimizeProperty =
            DependencyProperty.Register(nameof(ShowMinimize), typeof(bool), typeof(TitleBar), new PropertyMetadata(true));

        public static readonly DependencyProperty ShowMaximizeProperty =
            DependencyProperty.Register(nameof(ShowMaximize), typeof(bool), typeof(TitleBar), new PropertyMetadata(true));

        public string Title
        {
            get => (string)GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        public bool ShowMinimize
        {
            get => (bool)GetValue(ShowMinimizeProperty);
            set => SetValue(ShowMinimizeProperty, value);
        }

        public bool ShowMaximize
        {
            get => (bool)GetValue(ShowMaximizeProperty);
            set => SetValue(ShowMaximizeProperty, value);
        }

        private ChromedWindow? _owner;

        public TitleBar()
        {
            InitializeComponent();

            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            DetachOwner();
            _owner = Window.GetWindow(this) as ChromedWindow;
            if (_owner != null)
            {
                _owner.StateChanged += OnOwnerStateChanged;
                UpdateMaximizeGlyph();
            }
        }

        private void OnUnloaded(object sender, RoutedEventArgs e) => DetachOwner();

        private void DetachOwner()
        {
            if (_owner != null)
            {
                _owner.StateChanged -= OnOwnerStateChanged;
                _owner = null;
            }
        }

        private void OnOwnerStateChanged(object? sender, EventArgs e) => UpdateMaximizeGlyph();

        private void UpdateMaximizeGlyph()
        {
            if (_owner == null)
                return;

            var isMaximized = _owner.WindowState == WindowState.Maximized;
            MaximizeRestoreButton.Content = isMaximized ? "🗗" : "🗖";
            MaximizeRestoreButton.ToolTip = isMaximized ? "Restore" : "Maximize";
        }

        private void Border_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (!ShowMaximize && e.ClickCount == 2)
                return;

            _owner?.TitleBarMouseLeftButtonDown(e);
        }

        private void Minimize_Click(object sender, RoutedEventArgs e)
        {
            if (_owner != null)
                _owner.WindowState = WindowState.Minimized;
        }

        private void MaximizeRestore_Click(object sender, RoutedEventArgs e) => _owner?.ToggleMaximizeRestore();

        private void Close_Click(object sender, RoutedEventArgs e) => _owner?.Close();
    }
}
