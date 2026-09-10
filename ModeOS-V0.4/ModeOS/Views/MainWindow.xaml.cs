using System.Windows;
using ModeOS.Models;
using ModeOS.ViewModels;

namespace ModeOS.Views
{
    public partial class MainWindow : ChromedWindow
    {
        public MainWindow()
        {
            InitializeComponent();

            // DataContext is set in XAML, so register handlers in Loaded event when it's available
            Loaded += (sender, args) =>
            {
                if (DataContext is MainViewModel viewModel)
                {
                    viewModel.RequestOpenEditor += mode => OpenEditor(viewModel, mode);
                    viewModel.RequestConfirmDelete += mode => ConfirmDelete(viewModel, mode);
                }
            };
        }

        private void OpenEditor(MainViewModel viewModel, ModeDefinition? existingMode)
        {
            var editor = new ModeEditorWindow(viewModel.GetModeManager(), existingMode)
            {
                Owner = this
            };

            editor.ShowDialog();

            if (editor.WasSaved)
                viewModel.RefreshModesFromManager();
        }

        private void ConfirmDelete(MainViewModel viewModel, ModeDefinition mode)
        {
            var result = MessageBox.Show(
                $"Delete the '{mode.Name}' mode? This can't be undone.",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning,
                MessageBoxResult.No);

            if (result == MessageBoxResult.Yes)
                viewModel.ConfirmDeleteMode(mode);
        }
    }
}
