using System.Windows;
using ModeOS.Models;
using ModeOS.Services;
using ModeOS.ViewModels;

namespace ModeOS.Views
{
    public partial class ModeEditorWindow : ChromedWindow
    {
        public bool WasSaved { get; private set; }

        public ModeEditorWindow(ModeManager modeManager, ModeDefinition? existingMode)
        {
            InitializeComponent();

            var viewModel = new ModeEditorViewModel(modeManager, existingMode);

            viewModel.RequestClose += saved =>
            {
                WasSaved = saved;
                Close();
            };

            viewModel.RequestConfigureAction += (item, isNew) => OpenActionConfig(viewModel, item, isNew);
            viewModel.RequestConfirmDelete += () => ConfirmDeleteMode(viewModel);

            DataContext = viewModel;
        }

        /// <summary>
        /// Opens the Action Config modal. New actions are configured directly;
        /// existing actions are configured on a clone so Cancel never mutates
        /// the row still shown behind the dialog.
        /// </summary>
        private void OpenActionConfig(ModeEditorViewModel viewModel, ActionEditorItem original, bool isNew)
        {
            var editTarget = isNew ? original : original.Clone();

            var dialog = new ActionConfigWindow(editTarget, isNew)
            {
                Owner = this
            };

            dialog.ShowDialog();

            if (dialog.Confirmed)
                viewModel.ApplyConfiguredAction(original, editTarget, isNew);
        }

        private void ConfirmDeleteMode(ModeEditorViewModel viewModel)
        {
            var result = MessageBox.Show(
                "Delete this mode? This can't be undone.",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning,
                MessageBoxResult.No);

            if (result == MessageBoxResult.Yes)
                viewModel.ConfirmDeleteMode();
        }
    }
}
