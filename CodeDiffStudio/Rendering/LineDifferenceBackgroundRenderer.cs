using System.Globalization;
using System.Windows;
using System.Windows.Media;
using ICSharpCode.AvalonEdit.Document;
using ICSharpCode.AvalonEdit.Rendering;

namespace CodeDiffStudio.Rendering
{
    /// <summary>
    /// Draws backgrounds for lines containing differences.
    /// </summary>
    internal class LineDifferenceBackgroundRenderer : IBackgroundRenderer
    {
        /// <summary>
        /// The width of the mark drawn when a line ending differs.
        /// </summary>
        private const double LineEndingMarkWidth = 6;

        /// <summary>
        /// Gets the changed character ranges assigned to document line numbers. Each range counts
        /// from the start of its line and may include the line ending.
        /// </summary>
        public Dictionary<int, List<TextSegment>> CharacterRanges { get; } =
            new Dictionary<int, List<TextSegment>>();

        /// <summary>
        /// Gets the layer on which line backgrounds are drawn.
        /// </summary>
        public KnownLayer Layer
        {
            get
            {
                return KnownLayer.Background;
            }
        }

        /// <summary>
        /// Gets the background brushes assigned to document line numbers.
        /// </summary>
        public Dictionary<int, Brush> LineBackgrounds { get; } =
            new Dictionary<int, Brush>();

        /// <summary>
        /// Gets or sets the selected block's first line and line count.
        /// </summary>
        public (int FirstLine, int LineCount)? SelectedBlock { get; set; }

        /// <summary>
        /// Draws difference backgrounds for visible editor lines.
        /// </summary>
        /// <param name="textView">The editor view to draw on.</param>
        /// <param name="drawingContext">The drawing surface.</param>
        public void Draw(TextView textView, DrawingContext drawingContext)
        {
            if (!textView.VisualLinesValid)
            {
                return;
            }

            foreach (VisualLine visualLine in textView.VisualLines)
            {
                int lineNumber = visualLine.FirstDocumentLine.LineNumber;
                if (!this.LineBackgrounds.TryGetValue(lineNumber, out Brush? brush))
                {
                    continue;
                }

                if (this.SelectedBlock is { } block &&
                    lineNumber >= block.FirstLine &&
                    lineNumber - block.FirstLine < block.LineCount)
                {
                    brush = DifferenceBrushes.Selected;
                }

                double top = visualLine.VisualTop - textView.ScrollOffset.Y;
                Rect backgroundRectangle =
                    new Rect(0, top, textView.ActualWidth, visualLine.Height);

                drawingContext.DrawRectangle(brush, null, backgroundRectangle);
                this.DrawCharacterRanges(textView, drawingContext, visualLine);
            }
        }

        /// <summary>
        /// Draws the changed characters of one line on top of its line background.
        /// </summary>
        /// <param name="textView">The editor view to draw on.</param>
        /// <param name="drawingContext">The drawing surface.</param>
        /// <param name="visualLine">The line to draw.</param>
        private void DrawCharacterRanges(
            TextView textView,
            DrawingContext drawingContext,
            VisualLine visualLine)
        {
            DocumentLine line = visualLine.FirstDocumentLine;
            if (!this.CharacterRanges.TryGetValue(line.LineNumber, out List<TextSegment>? ranges))
            {
                return;
            }

            // Emoji and accented letters can use several positions, so find where each character starts.
            int[] characterStarts =
                StringInfo.ParseCombiningCharacters(textView.Document.GetText(line));

            foreach (TextSegment range in ranges)
            {
                // The line's length leaves out its line ending, so stop at the last visible character.
                int visibleEnd = Math.Min(range.EndOffset, line.Length);

                if (visibleEnd > range.StartOffset)
                {
                    // Widen the range to whole characters, because part of one has no width to draw.
                    int start = characterStarts.Last(index => index <= range.StartOffset);
                    int end = characterStarts.FirstOrDefault(index => index >= visibleEnd, line.Length);

                    TextSegment visibleRange = new TextSegment
                    {
                        StartOffset = line.Offset + start,
                        EndOffset = line.Offset + end,
                    };

                    foreach (Rect rectangle in BackgroundGeometryBuilder.GetRectsForSegment(
                        textView,
                        visibleRange))
                    {
                        drawingContext.DrawRectangle(
                            DifferenceBrushes.ChangedCharacters,
                            null,
                            rectangle);
                    }
                }

                if (range.EndOffset > line.Length)
                {
                    Point lineEnd = visualLine.GetVisualPosition(
                        visualLine.VisualLength,
                        VisualYPosition.LineTop) - textView.ScrollOffset;

                    drawingContext.DrawRectangle(
                        DifferenceBrushes.ChangedCharacters,
                        null,
                        new Rect(lineEnd.X, lineEnd.Y, LineEndingMarkWidth, visualLine.Height));
                }
            }
        }
    }
}
