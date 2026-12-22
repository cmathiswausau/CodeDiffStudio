using System.Windows.Media;

namespace CodeDiffStudio.Rendering
{
    /// <summary>
    /// Defines the background colors used to highlight differences.
    /// </summary>
    internal static class DifferenceBrushes
    {
        /// <summary>
        /// Gets the background for lines added in the right file.
        /// </summary>
        internal static Brush Added { get; } = Brushes.LightGreen;

        /// <summary>
        /// Gets the background for the changed characters inside a changed line.
        /// </summary>
        internal static Brush ChangedCharacters { get; } = Brushes.DarkOrange;

        /// <summary>
        /// Gets the background for changed lines in both files.
        /// </summary>
        internal static Brush Modified { get; } = Brushes.Gold;

        /// <summary>
        /// Gets the background for lines removed from the left file.
        /// </summary>
        internal static Brush Removed { get; } = Brushes.LightPink;

        /// <summary>
        /// Gets the background for lines in the selected difference block.
        /// </summary>
        internal static Brush Selected { get; } = Brushes.LightBlue;
    }
}
