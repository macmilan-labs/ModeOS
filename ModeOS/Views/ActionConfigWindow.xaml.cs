using System.Windows;
using Microsoft.Win32;
using ModeOS.ViewModels;

namespace ModeOS.Views
{
    /// <summary>
    /// Modal dialog for configuring a single action (SetPowerPlan/LaunchApp/CloseApp).
    /// Works on the ActionEditorItem it's given directly - the caller (ModeEditorWindow)
    /// is responsible for passing a clone when editing an existing action, so Cancel
    /// here never mutates anything the parent window still shows.
    /// </summary>
    public partial class ActionConfigWindow : ChromedWindow
    {
        private readonly ActionEditorItem _item;

        public bool Confirmed { get; private set; }
        public ActionEditorItem Item => _item;

        public ActionConfigWindow(ActionEditorItem item, bool isNew)
        {
            InitializeComponent();

            _item = item;
            DataContext = item;

            Title = isNew ? "Add Action" : "Edit Action";
            ConfirmButton.Content = isNew ? "Add to Mode" : "Save Action";
        }

        private void BrowseForApp_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Choose an application",
                Filter = "Executable files (*.exe;*.com;*.bat;*.cmd;*.msi)|*.exe;*.com;*.bat;*.cmd;*.msi|All files (*.*)|*.*"
            };

            if (dialog.ShowDialog(this) == true)
            {
                _item.AppPath = dialog.FileName;
            }
        }

        private void BrowseForWallpaper_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Choose a wallpaper image",
                Filter = "Image files (*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tiff;*.webp)|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tiff;*.webp|All files (*.*)|*.*"
            };

            if (dialog.ShowDialog(this) == true)
            {
                _item.WallpaperPath = dialog.FileName;
            }
        }

        private void Confirm_Click(object sender, RoutedEventArgs e)
        {
            var error = _item.Validate();
            if (error != null)
            {
                ValidationText.Text = error;
                ValidationText.Visibility = Visibility.Visible;
                return;
            }

            Confirmed = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Confirmed = false;
            Close();
        }
    }
}
