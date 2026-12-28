namespace ModeOS.ViewModels
{
    /// <summary>
    /// Sentinel object appended to the dashboard's card collection so the
    /// "Create New Mode" tile renders inline with the mode cards via WPF's
    /// implicit DataTemplate selection (matched by DataType), instead of
    /// needing a second nested ItemsControl or a DataTemplateSelector class.
    /// </summary>
    public sealed class CreateModeCardMarker
    {
        public static readonly CreateModeCardMarker Instance = new();
        private CreateModeCardMarker() { }
    }
}
