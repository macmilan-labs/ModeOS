using System.Windows;
using System.Windows.Input;
using System.Windows.Shell;

namespace ModeOS.Views
{
    /// <summary>
    /// Common base class for every ModeOS window (MainWindow, ModeEditorWindow,
    /// ActionConfigWindow). Applies the same custom window-chrome setup once,
    /// so every window gets identical drag/resize/maximize/minimize behavior
    /// instead of each window re-implementing it.
    ///
    /// The visual title bar itself is a separate reusable control, TitleBar.xaml,
    /// which talks back to whichever window hosts it through the internal
    /// methods below.
    /// </summary>
    public class ChromedWindow : Window
    {
        public ChromedWindow()
        {
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.CanResize;

            WindowChrome.SetWindowChrome(this, new WindowChrome
            {
                // CaptionHeight = 0: nothing is auto-draggable: the custom
                // TitleBar control handles dragging itself via DragMove().
                CaptionHeight = 0,
                ResizeBorderThickness = new Thickness(6),
                GlassFrameThickness = new Thickness(0),
                CornerRadius = new CornerRadius(0)
            });
        }

        /// <summary>
        /// Single click-drag moves the window; double-click toggles maximize/restore,
        /// matching standard Windows title bar behavior. Called by TitleBar.xaml.cs.
        /// </summary>
        internal void TitleBarMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                ToggleMaximizeRestore();
            }
            else if (e.LeftButton == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        internal void ToggleMaximizeRestore()
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }
    }
}
