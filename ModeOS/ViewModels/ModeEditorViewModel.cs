using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using ModeOS.Models;
using ModeOS.Services;

namespace ModeOS.ViewModels
{
    /// <summary>
    /// Drives the Mode Editor window. Works entirely on an in-memory copy of
    /// the mode being edited (or a fresh one, for Create) - nothing is written
    /// to ModeManager/config until Save succeeds, so Cancel is always safe.
    /// </summary>
    public class ModeEditorViewModel : INotifyPropertyChanged
    {
        private readonly ModeManager _modeManager;
        private readonly string? _originalId; // null when creating a new mode

        public bool IsNewMode => _originalId == null;
        public string WindowTitle => IsNewMode ? "Create Mode" : "Edit Mode";
        public string HeaderTitle => IsNewMode ? "Create New Mode" : $"Edit Mode: {Name}";
        public string HeaderSubtitle => IsNewMode
            ? "Configure settings, launch applications, and automate system tasks."
            : "Modify the name, icon, and sequence of actions for this mode.";

        private string _name;
        public string Name
        {
            get => _name;
            set { _name = value; OnPropertyChanged(); OnPropertyChanged(nameof(HeaderTitle)); }
        }

        private string _icon;
        public string Icon
        {
            get => _icon;
            set { _icon = value; OnPropertyChanged(); }
        }

        public ObservableCollection<ActionEditorItem> Actions { get; } = new();

        public bool HasNoActions => Actions.Count == 0;

        private string _validationMessage = "";
        public string ValidationMessage
        {
            get => _validationMessage;
            set { _validationMessage = value; OnPropertyChanged(); OnPropertyChanged(nameof(HasValidationMessage)); }
        }

        public bool HasValidationMessage => !string.IsNullOrEmpty(ValidationMessage);

        /// <summary>Raised when the editor should close. Payload is true if the user saved (or deleted).</summary>
        public event Action<bool>? RequestClose;

        /// <summary>Raised when an action should be configured in the modal dialog. Payload: (item to edit, isNew).</summary>
        public event Action<ActionEditorItem, bool>? RequestConfigureAction;

        /// <summary>Raised when the user clicks Delete Mode - the View should confirm before ConfirmDeleteMode runs.</summary>
        public event Action? RequestConfirmDelete;

        public RelayCommand AddActionCommand { get; }
        public RelayCommand EditActionCommand { get; }
        public RelayCommand RemoveActionCommand { get; }
        public RelayCommand MoveActionUpCommand { get; }
        public RelayCommand MoveActionDownCommand { get; }
        public RelayCommand SaveCommand { get; }
        public RelayCommand CancelCommand { get; }
        public RelayCommand DeleteModeCommand { get; }

        public ModeEditorViewModel(ModeManager modeManager, ModeDefinition? existingMode)
        {
            _modeManager = modeManager;
            _originalId = existingMode?.Id;

            _name = existingMode?.Name ?? "";
            _icon = existingMode?.Icon ?? "🔷";

            if (existingMode != null)
            {
                foreach (var action in existingMode.Actions)
                    Actions.Add(ActionEditorItem.FromModeAction(action));
            }

            Actions.CollectionChanged += (s, e) => OnPropertyChanged(nameof(HasNoActions));

            AddActionCommand = new RelayCommand(_ => RequestConfigureAction?.Invoke(new ActionEditorItem(), true));
            EditActionCommand = new RelayCommand(param =>
            {
                if (param is ActionEditorItem item)
                    RequestConfigureAction?.Invoke(item, false);
            });
            RemoveActionCommand = new RelayCommand(param =>
            {
                if (param is ActionEditorItem item)
                    Actions.Remove(item);
            });
            MoveActionUpCommand = new RelayCommand(param =>
            {
                if (param is ActionEditorItem item)
                    MoveAction(item, -1);
            });
            MoveActionDownCommand = new RelayCommand(param =>
            {
                if (param is ActionEditorItem item)
                    MoveAction(item, 1);
            });

            SaveCommand = new RelayCommand(_ => Save());
            CancelCommand = new RelayCommand(_ => RequestClose?.Invoke(false));
            DeleteModeCommand = new RelayCommand(_ => RequestConfirmDelete?.Invoke(), _ => !IsNewMode);
        }

        /// <summary>Called by the View once the user has confirmed deletion. Closes the editor as a "changed" result.</summary>
        public void ConfirmDeleteMode()
        {
            if (_originalId != null)
            {
                try
                {
                    _modeManager.DeleteMode(_originalId);
                }
                catch (Exception ex)
                {
                    ValidationMessage = $"Failed to delete mode: {ex.Message}";
                    return;
                }
            }

            RequestClose?.Invoke(true);
        }

        /// <summary>
        /// Called by the View after the Action Config dialog closes with a save.
        /// For a new action, appends it; for an edited action, replaces it in place
        /// so ordering is preserved.
        /// </summary>
        public void ApplyConfiguredAction(ActionEditorItem original, ActionEditorItem result, bool isNew)
        {
            if (isNew)
            {
                Actions.Add(result);
                return;
            }

            var index = Actions.IndexOf(original);
            if (index >= 0)
                Actions[index] = result;
        }

        private void MoveAction(ActionEditorItem item, int direction)
        {
            var index = Actions.IndexOf(item);
            var newIndex = index + direction;
            if (index < 0 || newIndex < 0 || newIndex >= Actions.Count)
                return;

            Actions.Move(index, newIndex);
        }

        private void Save()
        {
            // --- Validate mode-level fields ---
            if (string.IsNullOrWhiteSpace(Name))
            {
                ValidationMessage = "Mode name can't be empty.";
                return;
            }

            if (string.IsNullOrWhiteSpace(Icon))
            {
                ValidationMessage = "Pick an icon/emoji for this mode.";
                return;
            }

            if (Actions.Count == 0)
            {
                ValidationMessage = "Add at least one action.";
                return;
            }

            // --- Validate each action ---
            foreach (var action in Actions)
            {
                var error = action.Validate();
                if (error != null)
                {
                    ValidationMessage = error;
                    return;
                }
            }

            // --- Resolve id: keep existing id when editing, generate a unique slug when creating ---
            var id = _originalId ?? GenerateIdFromName(Name);

            var mode = new ModeDefinition
            {
                Id = id,
                Name = Name.Trim(),
                Icon = Icon.Trim(),
                Actions = Actions.Select(a => a.ToModeAction()).ToList()
            };

            try
            {
                _modeManager.AddOrUpdateMode(mode);
            }
            catch (Exception ex)
            {
                ValidationMessage = $"Failed to save mode: {ex.Message}";
                return;
            }

            RequestClose?.Invoke(true);
        }

        private string GenerateIdFromName(string name)
        {
            var slug = new string(name.Trim().ToLowerInvariant()
                .Select(c => char.IsLetterOrDigit(c) ? c : '-')
                .ToArray());

            while (slug.Contains("--"))
                slug = slug.Replace("--", "-");

            slug = slug.Trim('-');

            if (string.IsNullOrEmpty(slug))
                slug = "mode";

            // Guarantee uniqueness even if two different names slugify to the same thing.
            var candidate = slug;
            var suffix = 1;
            while (_modeManager.IsIdTaken(candidate))
                candidate = $"{slug}-{++suffix}";

            return candidate;
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
