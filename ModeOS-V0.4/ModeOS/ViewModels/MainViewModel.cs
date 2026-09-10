using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using ModeOS.Configuration;
using ModeOS.Models;
using ModeOS.Services;
using ModeOS.Windows;

namespace ModeOS.ViewModels
{
    /// <summary>
    /// Connects the View to the Mode Engine. Contains UI-facing state only -
    /// no Windows-system logic lives here, it all goes through ModeManager.
    ///
    /// Opening the editor window and showing confirmation dialogs are UI
    /// concerns, so this ViewModel doesn't do them directly - it raises
    /// events that MainWindow.xaml.cs (the View) handles. That keeps this
    /// class free of any System.Windows.Window / MessageBox references.
    /// </summary>
    public class MainViewModel : INotifyPropertyChanged
    {
        private readonly ModeManager _modeManager;

        public ObservableCollection<ModeDefinition> Modes { get; } = new();

        /// <summary>
        /// The full set of dashboard tiles: every mode plus one CreateModeCardMarker
        /// at the end, so the "Create New Mode" tile flows in the same WrapPanel as
        /// the mode cards. Kept in sync with Modes in RefreshModesFromManager().
        /// </summary>
        public ObservableCollection<object> DashboardCards { get; } = new();

        private ModeDefinition? _activeMode;
        public ModeDefinition? ActiveMode
        {
            get => _activeMode;
            private set { _activeMode = value; OnPropertyChanged(); OnPropertyChanged(nameof(HasActiveMode)); }
        }

        public bool HasActiveMode => ActiveMode != null;

        private string _activeModeText = "No mode active";
        public string ActiveModeText
        {
            get => _activeModeText;
            private set { _activeModeText = value; OnPropertyChanged(); }
        }

        private string _statusText = "Ready.";
        public string StatusText
        {
            get => _statusText;
            private set { _statusText = value; OnPropertyChanged(); }
        }

        public RelayCommand ActivateModeCommand { get; }
        public RelayCommand CreateModeCommand { get; }
        public RelayCommand EditModeCommand { get; }
        public RelayCommand DeleteModeCommand { get; }

        /// <summary>Raised when the editor should open. Payload is null for Create, or the mode to Edit.</summary>
        public event Action<ModeDefinition?>? RequestOpenEditor;

        /// <summary>Raised when the user asked to delete a mode - the View should confirm, then call ConfirmDeleteMode.</summary>
        public event Action<ModeDefinition>? RequestConfirmDelete;

        public MainViewModel()
        {
            var configService = new ConfigurationService();
            var actionExecutor = new ActionExecutor();
            _modeManager = new ModeManager(configService, actionExecutor);

            _modeManager.LoadModes();
            RefreshModesFromManager();

            _modeManager.ActiveModeChanged += (s, e) =>
            {
                ActiveMode = _modeManager.ActiveMode;
                ActiveModeText = _modeManager.ActiveMode != null
                    ? $"{_modeManager.ActiveMode.Icon} {_modeManager.ActiveMode.Name} is active"
                    : "No mode active";
            };

            ActivateModeCommand = new RelayCommand(OnActivateMode);
            CreateModeCommand = new RelayCommand(_ => RequestOpenEditor?.Invoke(null));
            EditModeCommand = new RelayCommand(param =>
            {
                if (param is ModeDefinition mode)
                    RequestOpenEditor?.Invoke(mode);
            });
            DeleteModeCommand = new RelayCommand(param =>
            {
                if (param is ModeDefinition mode)
                    RequestConfirmDelete?.Invoke(mode);
            });
        }

        /// <summary>Exposed so the View can pass the same ModeManager instance into the editor.</summary>
        public ModeManager GetModeManager() => _modeManager;

        /// <summary>Called by the View after the editor closes with a save, or after a confirmed delete.</summary>
        public void RefreshModesFromManager()
        {
            Modes.Clear();
            foreach (var mode in _modeManager.Modes)
                Modes.Add(mode);

            DashboardCards.Clear();
            foreach (var mode in _modeManager.Modes)
                DashboardCards.Add(mode);
            DashboardCards.Add(CreateModeCardMarker.Instance);
        }

        /// <summary>Called by the View once the user has confirmed a delete.</summary>
        public void ConfirmDeleteMode(ModeDefinition mode)
        {
            _modeManager.DeleteMode(mode.Id);
            RefreshModesFromManager();
            StatusText = $"Deleted mode '{mode.Name}'.";
        }

        private void OnActivateMode(object? parameter)
        {
            if (parameter is not string modeId)
                return;

            StatusText = $"Activating {modeId}...";
            _modeManager.ActivateMode(modeId);
            StatusText = $"Done. See log for details ({Logger.GetLogFilePath()})";
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
