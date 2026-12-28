using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using ModeOS.Configuration;
using ModeOS.Models;
using ModeOS.Services;
using ModeOS.Windows;

namespace ModeOS.ViewModels
{
    /// <summary>
    /// Connects the View to the Mode Engine. Contains UI-facing state only -
    /// no Windows-system logic lives here, it all goes through ModeManager.
    /// </summary>
    public class MainViewModel : INotifyPropertyChanged
    {
        private readonly ModeManager _modeManager;
        private readonly IAppLogger _logger;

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

        private bool _isActivating;
        public bool IsActivating
        {
            get => _isActivating;
            private set
            {
                if (_isActivating == value)
                    return;
                _isActivating = value;
                OnPropertyChanged();
                CommandManager.InvalidateRequerySuggested();
            }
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
            : this(CreateDefaultModeManager(), Logger.Default)
        {
        }

        public MainViewModel(ModeManager modeManager, IAppLogger? logger = null)
        {
            _modeManager = modeManager ?? throw new ArgumentNullException(nameof(modeManager));
            _logger = logger ?? Logger.Default;

            _modeManager.LoadModes();
            RefreshModesFromManager();

            _modeManager.ActiveModeChanged += OnActiveModeChanged;

            ActivateModeCommand = new RelayCommand(
                param => _ = OnActivateModeAsync(param),
                _ => !IsActivating);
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

        private static ModeManager CreateDefaultModeManager()
        {
            var logger = Logger.Default;
            var configService = new ConfigurationService(logger: logger);
            var actionExecutor = new ActionExecutor(logger: logger);
            return new ModeManager(configService, actionExecutor, logger);
        }

        private void OnActiveModeChanged(object? sender, EventArgs e)
        {
            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher != null && !dispatcher.CheckAccess())
            {
                dispatcher.BeginInvoke(() => ActiveMode = _modeManager.ActiveMode);
                return;
            }

            ActiveMode = _modeManager.ActiveMode;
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
            try
            {
                _modeManager.DeleteMode(mode.Id);
                RefreshModesFromManager();
                StatusText = $"Deleted mode '{mode.Name}'.";
            }
            catch (Exception ex)
            {
                _logger.Log($"ERROR deleting mode '{mode.Id}': {ex.Message}");
                StatusText = $"Failed to delete '{mode.Name}': {ex.Message}";
            }
        }

        private async Task OnActivateModeAsync(object? parameter)
        {
            if (parameter is not string modeId || IsActivating)
                return;

            IsActivating = true;
            StatusText = $"Activating '{modeId}'...";

            try
            {
                var report = await _modeManager.ActivateModeAsync(modeId);
                StatusText = FormatActivationStatus(report);
            }
            catch (Exception ex)
            {
                _logger.Log($"ERROR activating mode '{modeId}': {ex.Message}");
                StatusText = $"Failed to activate '{modeId}': {ex.Message}";
            }
            finally
            {
                IsActivating = false;
            }
        }

        private string FormatActivationStatus(ModeExecutionReport report)
        {
            if (report.WasSkippedAsBusy)
                return "Another mode is currently activating. Try again in a moment.";

            if (!report.WasFound)
                return $"Mode '{report.ModeId}' was not found.";

            if (report.AllSucceeded)
                return $"Activated '{report.ModeName}' ({report.SucceededCount} action(s)).";

            if (report.ShouldMarkActive)
                return $"Activated '{report.ModeName}' with {report.FailedCount}/{report.Results.Count} failed. Log: {_logger.GetLogFilePath()}";

            return $"Failed to activate '{report.ModeName}' ({report.FailedCount}/{report.Results.Count} failed). Log: {_logger.GetLogFilePath()}";
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
