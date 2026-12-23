using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using ICSharpCode.AvalonEdit.Editing;
using ICSharpCode.AvalonEdit.Rendering;

namespace CodeDiffStudio.Rendering
{
    /// <summary>
    /// Shows a symbol beside each added, removed or changed line, so the kind of difference does
    /// not depend on color alone.
    /// </summary>
    internal class DifferenceMarkerMargin : AbstractMargin
    {
        /// <summary>
        /// The symbol for lines added in the right file.
        /// </summary>
        internal const string Added = "+";

        /// <summary>
        /// The symbol for changed lines in both files.
        /// </summary>
        internal const string Modified = "~";

        /// <summary>
        /// The symbol for lines removed from the left file.
        /// </summary>
        internal const string Removed = "−";

        /// <summary>
        /// The space on each side of the symbol.
        /// </summary>
        private const double SidePadding = 3;

        /// <summary>
        /// Gets the symbols assigned to document line numbers.
        /// </summary>
        public Dictionary<int, string> LineMarkers { get; } =
            new Dictionary<int, string>();

        /// <summary>
        /// Reserves enough width for one symbol.
        /// </summary>
        /// <param name="availableSize">The space available to the margin.</param>
        /// <returns>The size the margin needs.</returns>
        protected override Size MeasureOverride(Size availableSize)
        {
            return new Size(this.CreateText(Added).Width + (2 * SidePadding), 0);
        }

        /// <summary>
        /// Draws the symbols beside the visible lines.
        /// </summary>
        /// <param name="drawingContext">The drawing surface.</param>
        protected override void OnRender(DrawingContext drawingContext)
        {
            if (this.TextView is null || !this.TextView.VisualLinesValid)
            {
                return;
            }

            foreach (VisualLine visualLine in this.TextView.VisualLines)
            {
                int lineNumber = visualLine.FirstDocumentLine.LineNumber;
                if (!this.LineMarkers.TryGetValue(lineNumber, out string? marker))
                {
                    continue;
                }

                double top = visualLine.GetTextLineVisualYPosition(
                    visualLine.TextLines[0],
                    VisualYPosition.TextTop) - this.TextView.VerticalOffset;

                drawingContext.DrawText(this.CreateText(marker), new Point(SidePadding, top));
            }
        }

        /// <summary>
        /// Redraws the symbols when the editor scrolls or its visible lines change.
        /// </summary>
        /// <param name="oldTextView">The previous editor view.</param>
        /// <param name="newTextView">The new editor view.</param>
        protected override void OnTextViewChanged(TextView oldTextView, TextView newTextView)
        {
            if (oldTextView is not null)
            {
                oldTextView.VisualLinesChanged -= this.TextView_VisualLinesChanged;
            }

            base.OnTextViewChanged(oldTextView, newTextView);

            if (newTextView is not null)
            {
                newTextView.VisualLinesChanged += this.TextView_VisualLinesChanged;
            }
        }

        /// <summary>
        /// Prepares a symbol for drawing in the editor's font.
        /// </summary>
        /// <param name="marker">The symbol to prepare.</param>
        /// <returns>The text to draw.</returns>
        private FormattedText CreateText(string marker)
        {
            Typeface typeface = new Typeface(
                TextElement.GetFontFamily(this),
                FontStyles.Normal,
                FontWeights.Bold,
                FontStretches.Normal);

            return new FormattedText(
                marker,
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                typeface,
                TextElement.GetFontSize(this),
                TextElement.GetForeground(this),
                VisualTreeHelper.GetDpi(this).PixelsPerDip);
        }

        /// <summary>
        /// Redraws the symbols after the visible lines change.
        /// </summary>
        /// <param name="sender">The editor view that raised the event.</param>
        /// <param name="e">The event data.</param>
        private void TextView_VisualLinesChanged(object? sender, EventArgs e)
        {
            this.InvalidateVisual();
        }
    }
}
