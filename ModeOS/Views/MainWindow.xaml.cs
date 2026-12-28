using System.Windows;
using ModeOS.Models;
using ModeOS.ViewModels;

namespace ModeOS.Views
{
    public partial class MainWindow : ChromedWindow
    {
        private MainViewModel? _attachedViewModel;

        public MainWindow()
        {
            InitializeComponent();

            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            DetachViewModel();
            if (DataContext is MainViewModel viewModel)
            {
                _attachedViewModel = viewModel;
                viewModel.RequestOpenEditor += OnRequestOpenEditor;
                viewModel.RequestConfirmDelete += OnRequestConfirmDelete;
            }
        }

        private void OnUnloaded(object sender, RoutedEventArgs e) => DetachViewModel();

        private void DetachViewModel()
        {
            if (_attachedViewModel != null)
            {
                _attachedViewModel.RequestOpenEditor -= OnRequestOpenEditor;
                _attachedViewModel.RequestConfirmDelete -= OnRequestConfirmDelete;
                _attachedViewModel = null;
            }
        }

        private void OnRequestOpenEditor(ModeDefinition? existingMode)
        {
            if (_attachedViewModel == null)
                return;

            var editor = new ModeEditorWindow(_attachedViewModel.GetModeManager(), existingMode)
            {
                Owner = this
            };

            editor.ShowDialog();

            if (editor.WasSaved)
                _attachedViewModel.RefreshModesFromManager();
        }

        private void OnRequestConfirmDelete(ModeDefinition mode)
        {
            if (_attachedViewModel == null)
                return;

            var result = MessageBox.Show(
                $"Delete the '{mode.Name}' mode? This can't be undone.",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning,
                MessageBoxResult.No);

            if (result == MessageBoxResult.Yes)
                _attachedViewModel.ConfirmDeleteMode(mode);
        }
    }
}
