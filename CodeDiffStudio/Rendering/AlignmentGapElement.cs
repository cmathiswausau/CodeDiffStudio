using System.Windows.Controls;
using System.Windows.Documents;
using ICSharpCode.AvalonEdit.Document;
using ICSharpCode.AvalonEdit.Rendering;

namespace CodeDiffStudio.Rendering
{
    /// <summary>
    /// Makes one editor line taller, which leaves an empty gap above or below its text. The gap is
    /// not part of the document, so it has no line number and is never copied.
    /// </summary>
    internal class AlignmentGapElement : InlineObjectElement
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="AlignmentGapElement" /> class.
        /// </summary>
        /// <param name="textView">The editor view that shows the line.</param>
        /// <param name="linesAbove">The number of empty lines to show above the text.</param>
        /// <param name="linesBelow">The number of empty lines to show below the text.</param>
        internal AlignmentGapElement(TextView textView, int linesAbove, int linesBelow)
            : base(0, new Border { Width = 0 })
        {
            double lineHeight = textView.DefaultLineHeight;
            this.HeightAbove = linesAbove * lineHeight;
            this.HeightBelow = linesBelow * lineHeight;

            // The invisible border is as tall as the gap and the text together. The baseline tells
            // WPF where the text sits inside that height.
            Border spacer = (Border)this.Element;
            spacer.Height = this.HeightAbove + lineHeight + this.HeightBelow;
            TextBlock.SetBaselineOffset(spacer, this.HeightAbove + textView.DefaultBaseline);
        }

        /// <summary>
        /// Gets a value indicating whether this element decides where the caret can stop at the
        /// start of its line.
        /// </summary>
        public override bool HandlesLineBorders
        {
            get
            {
                return true;
            }
        }

        /// <summary>
        /// Gets the height of the gap above the text.
        /// </summary>
        internal double HeightAbove { get; }

        /// <summary>
        /// Gets the height of the gap below the text.
        /// </summary>
        internal double HeightBelow { get; }

        /// <summary>
        /// Lets the caret stop only after this element, where the line's text starts. Without this,
        /// the arrow keys would stop twice at the start of the line.
        /// </summary>
        /// <param name="visualColumn">The column to search from.</param>
        /// <param name="direction">The direction to search.</param>
        /// <param name="mode">The kind of caret position to find.</param>
        /// <returns>The next caret column, or -1 when there is none in that direction.</returns>
        public override int GetNextCaretPosition(
            int visualColumn,
            LogicalDirection direction,
            CaretPositioningMode mode)
        {
            int textStart = this.VisualColumn + this.VisualLength;
            bool isAhead = direction == LogicalDirection.Forward
                ? visualColumn < textStart
                : visualColumn > textStart;

            return isAhead ? textStart : -1;
        }
    }
}
