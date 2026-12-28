namespace ModeOS.Services
{
    /// <summary>
    /// Logging abstraction so services and tests can redirect or capture logs
    /// without writing into the user's %AppData%\ModeOS\modeos.log file.
    /// </summary>
    public interface IAppLogger
    {
        void Log(string message);
        string GetLogFilePath();
    }
}
