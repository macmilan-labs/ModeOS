using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ModeOS.Views
{
    /// <summary>
    /// Shared custom title bar used by every ModeOS window. On load, it finds
    /// the ChromedWindow that hosts it (via Window.GetWindow) and operates on
    /// that window directly - so a window only needs to place
    /// &lt;views:TitleBar Title="..."/&gt; in its XAML with no extra code-behind.
    /// </summary>
    public partial class TitleBar : UserControl
    {
        public static readonly DependencyProperty TitleProperty =
            DependencyProperty.Register(nameof(Title), typeof(string), typeof(TitleBar), new PropertyMetadata("ModeOS"));

        public string Title
        {
            get => (string)GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        private ChromedWindow? _owner;

        public TitleBar()
        {
            InitializeComponent();

            Loaded += (s, e) =>
            {
                _owner = Window.GetWindow(this) as ChromedWindow;
                if (_owner != null)
                {
                    _owner.StateChanged += (_, _) => UpdateMaximizeGlyph();
                    UpdateMaximizeGlyph();
                }
            };
        }

        private void UpdateMaximizeGlyph()
        {
            if (_owner == null)
                return;

            var isMaximized = _owner.WindowState == WindowState.Maximized;
            MaximizeRestoreButton.Content = isMaximized ? "🗗" : "🗖";
            MaximizeRestoreButton.ToolTip = isMaximized ? "Restore" : "Maximize";
        }

        private void Border_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) =>
            _owner?.TitleBarMouseLeftButtonDown(e);

        private void Minimize_Click(object sender, RoutedEventArgs e)
        {
            if (_owner != null)
                _owner.WindowState = WindowState.Minimized;
        }

        private void MaximizeRestore_Click(object sender, RoutedEventArgs e) => _owner?.ToggleMaximizeRestore();

        private void Close_Click(object sender, RoutedEventArgs e) => _owner?.Close();
    }
}
