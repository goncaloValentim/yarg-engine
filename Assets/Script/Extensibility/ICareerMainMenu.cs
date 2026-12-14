namespace YARG.Extensibility
{
    /// <summary>
    /// Optional, implemented by a front end that replaces YARG's main menu. When the registered
    /// <see cref="ICareerFrontEnd"/> also implements this interface, YARG never loads its own menu
    /// scene: at startup, and whenever YARG would return to its menu, it unloads its current scene
    /// and calls <see cref="ShowMainMenu"/> instead.
    /// </summary>
    public interface ICareerMainMenu
    {
        /// <summary>Called with no YARG scene loaded. The song library may still be scanning.</summary>
        void ShowMainMenu();
    }
}
