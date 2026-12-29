namespace CodeDiffStudio.Core
{
    /// <summary>
    /// Contains the choices the app keeps between runs. A new object holds the defaults.
    /// </summary>
    public sealed class AppSettings
    {
        /// <summary>
        /// Gets the folder where the file windows start while no last folder is known, or null to use
        /// the folder the app runs from.
        /// </summary>
        public string? DefaultFolder { get; init; }

        /// <summary>
        /// Gets a value indicating whether the window was maximized.
        /// </summary>
        public bool IsWindowMaximized { get; init; }

        /// <summary>
        /// Gets the folder of the last file opened for comparison, or null when there is none.
        /// </summary>
        public string? LastFileFolder { get; init; }

        /// <summary>
        /// Gets the folder of the last settings file the user chose, or null when there is none.
        /// </summary>
        public string? LastSettingsFolder { get; init; }

        /// <summary>
        /// Gets the left pane's share of the width of both panes, from 0 to 1. The default is half.
        /// </summary>
        public double LeftPaneShare { get; init; } = 0.5;

        /// <summary>
        /// Gets the active comparison rules.
        /// </summary>
        public ComparisonRules Rules { get; init; } = ComparisonRules.Exact;

        /// <summary>
        /// Gets a value indicating whether the app saves its settings without being asked.
        /// </summary>
        public bool SaveAutomatically { get; init; } = true;

        /// <summary>
        /// Gets the window's height when it is not maximized, or null when none was saved.
        /// </summary>
        public double? WindowHeight { get; init; }

        /// <summary>
        /// Gets the position of the window's left edge when it is not maximized, or null when none
        /// was saved.
        /// </summary>
        public double? WindowLeft { get; init; }

        /// <summary>
        /// Gets the position of the window's top edge when it is not maximized, or null when none
        /// was saved.
        /// </summary>
        public double? WindowTop { get; init; }

        /// <summary>
        /// Gets the window's width when it is not maximized, or null when none was saved.
        /// </summary>
        public double? WindowWidth { get; init; }
    }
}
