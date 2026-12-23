using System.Windows;
using System.Windows.Media;

namespace CodeDiffStudio.Rendering
{
    /// <summary>
    /// Defines the background colors used to highlight differences.
    /// </summary>
    public static class DifferenceBrushes
    {
        /// <summary>
        /// Gets the background for lines added in the right file.
        /// </summary>
        public static Brush Added { get; } = Brushes.LightGreen;

        /// <summary>
        /// Gets the stripes shown beside a gap where the other file has added lines.
        /// </summary>
        public static Brush AddedGapStripes { get; } =
            CreateStripes(Color.FromRgb(227, 251, 227), Color.FromRgb(111, 201, 111));

        /// <summary>
        /// Gets the background for the changed characters inside a changed line.
        /// </summary>
        public static Brush ChangedCharacters { get; } = Brushes.DarkOrange;

        /// <summary>
        /// Gets the background for gaps where only the other file has lines.
        /// </summary>
        public static Brush Gap { get; } = Brushes.Gainsboro;

        /// <summary>
        /// Gets the background for changed lines in both files.
        /// </summary>
        public static Brush Modified { get; } = Brushes.Gold;

        /// <summary>
        /// Gets the background for lines removed from the left file.
        /// </summary>
        public static Brush Removed { get; } = Brushes.LightPink;

        /// <summary>
        /// Gets the stripes shown beside a gap where the other file has removed lines.
        /// </summary>
        public static Brush RemovedGapStripes { get; } =
            CreateStripes(Color.FromRgb(255, 233, 236), Color.FromRgb(238, 143, 156));

        /// <summary>
        /// Gets the background for lines in the selected difference block.
        /// </summary>
        public static Brush Selected { get; } = Brushes.LightBlue;

        /// <summary>
        /// Creates diagonal stripes by repeating a small two-color pattern.
        /// </summary>
        /// <param name="background">The color between the stripes.</param>
        /// <param name="stripe">The color of the stripes.</param>
        /// <returns>The striped brush.</returns>
        private static LinearGradientBrush CreateStripes(Color background, Color stripe)
        {
            LinearGradientBrush stripes = new LinearGradientBrush
            {
                MappingMode = BrushMappingMode.Absolute,
                SpreadMethod = GradientSpreadMethod.Repeat,
                StartPoint = new Point(0, 0),
                EndPoint = new Point(4, 4),
            };

            // Two stops at the same position make a sharp edge instead of a gradual fade.
            stripes.GradientStops.Add(new GradientStop(background, 0));
            stripes.GradientStops.Add(new GradientStop(background, 0.7));
            stripes.GradientStops.Add(new GradientStop(stripe, 0.7));
            stripes.GradientStops.Add(new GradientStop(stripe, 1));

            // A frozen brush can't change, so every window can safely share it.
            stripes.Freeze();
            return stripes;
        }
    }
}
