using ICSharpCode.AvalonEdit.Document;
using ICSharpCode.AvalonEdit.Rendering;

namespace CodeDiffStudio.Rendering
{
    /// <summary>
    /// Adds empty gaps to an editor where the other file has extra lines, so matching lines stay
    /// level. The document text is never changed.
    /// </summary>
    internal class AlignmentGapGenerator : VisualLineElementGenerator
    {
        /// <summary>
        /// The number of empty lines to show above each document line number.
        /// </summary>
        private readonly Dictionary<int, int> gapsAbove = new Dictionary<int, int>();

        /// <summary>
        /// The editor view that shows the gaps.
        /// </summary>
        private readonly TextView textView;

        /// <summary>
        /// The number of empty lines to show below the document's last line.
        /// </summary>
        private int gapAtEnd;

        /// <summary>
        /// Initializes a new instance of the <see cref="AlignmentGapGenerator" /> class.
        /// </summary>
        /// <param name="textView">The editor view that shows the gaps.</param>
        internal AlignmentGapGenerator(TextView textView)
        {
            this.textView = textView;
        }

        /// <summary>
        /// Creates the gap for the line that the editor is preparing.
        /// </summary>
        /// <param name="offset">The position of the line's start in the document.</param>
        /// <returns>The gap to show.</returns>
        public override VisualLineElement ConstructElement(int offset)
        {
            DocumentLine line = this.CurrentContext.VisualLine.FirstDocumentLine;
            return new AlignmentGapElement(
                this.textView,
                this.GetGapAbove(line),
                this.GetGapBelow(line));
        }

        /// <summary>
        /// Finds where the editor should ask for a gap: the start of any line that has one.
        /// </summary>
        /// <param name="startOffset">The position to search from.</param>
        /// <returns>The line's start, or -1 when the line has no gap.</returns>
        public override int GetFirstInterestedOffset(int startOffset)
        {
            DocumentLine line = this.CurrentContext.VisualLine.FirstDocumentLine;
            bool hasGap = this.GetGapAbove(line) > 0 || this.GetGapBelow(line) > 0;
            return hasGap && startOffset <= line.Offset ? line.Offset : -1;
        }

        /// <summary>
        /// Replaces the gaps with the ones needed for a new comparison.
        /// </summary>
        /// <param name="lineNumbers">
        /// This side's line number for each aligned row, or <see langword="null" /> where only the
        /// other file has a line.
        /// </param>
        internal void ShowGaps(IEnumerable<int?> lineNumbers)
        {
            TextDocument document = this.textView.Document;
            HashSet<int> linesToMeasure = new HashSet<int>(this.gapsAbove.Keys);
            this.gapsAbove.Clear();

            int missingLines = 0;
            int lastLineNumber = 0;

            foreach (int? lineNumber in lineNumbers)
            {
                if (lineNumber is null)
                {
                    missingLines++;
                    continue;
                }

                lastLineNumber = lineNumber.Value;
                if (missingLines > 0)
                {
                    this.gapsAbove[lastLineNumber] = missingLines;
                    missingLines = 0;
                }
            }

            // A file that ends with a line ending, or is empty, has one more empty line in the
            // editor. The gap goes above that line, or below the last line when there isn't one.
            this.gapAtEnd = 0;
            if (missingLines > 0 && lastLineNumber < document.LineCount)
            {
                this.gapsAbove[lastLineNumber + 1] = missingLines;
            }
            else
            {
                this.gapAtEnd = missingLines;
            }

            // The editor assumes lines it hasn't shown yet have the normal height. Measure every
            // line that has a gap, or had one before, so the scroll position is right.
            linesToMeasure.UnionWith(this.gapsAbove.Keys);
            linesToMeasure.Add(document.LineCount);
            this.textView.Redraw();

            foreach (int lineNumber in linesToMeasure.Where(number => number <= document.LineCount))
            {
                this.textView.GetOrConstructVisualLine(document.GetLineByNumber(lineNumber));
            }
        }

        /// <summary>
        /// Gets the number of empty lines to show above a line.
        /// </summary>
        /// <param name="line">The document line.</param>
        /// <returns>The number of empty lines.</returns>
        private int GetGapAbove(DocumentLine line)
        {
            return this.gapsAbove.GetValueOrDefault(line.LineNumber);
        }

        /// <summary>
        /// Gets the number of empty lines to show below a line.
        /// </summary>
        /// <param name="line">The document line.</param>
        /// <returns>The number of empty lines.</returns>
        private int GetGapBelow(DocumentLine line)
        {
            return line.NextLine is null ? this.gapAtEnd : 0;
        }
    }
}
