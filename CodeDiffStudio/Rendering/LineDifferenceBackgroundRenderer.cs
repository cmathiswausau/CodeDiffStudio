using System.Globalization;
using System.Windows;
using System.Windows.Documents;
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
                Rect textArea = DrawGaps(textView, drawingContext, visualLine);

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

                drawingContext.DrawRectangle(brush, null, textArea);
                this.DrawCharacterRanges(textView, drawingContext, visualLine, textArea);
            }
        }

        /// <summary>
        /// Draws the gap above and below a line's text, if it has any.
        /// </summary>
        /// <param name="textView">The editor view to draw on.</param>
        /// <param name="drawingContext">The drawing surface.</param>
        /// <param name="visualLine">The line to draw.</param>
        /// <returns>The part of the line that holds its text.</returns>
        private static Rect DrawGaps(
            TextView textView,
            DrawingContext drawingContext,
            VisualLine visualLine)
        {
            double top = visualLine.VisualTop - textView.ScrollOffset.Y;
            double width = textView.ActualWidth;

            AlignmentGapElement? gap =
                visualLine.Elements.OfType<AlignmentGapElement>().FirstOrDefault();

            if (gap is null)
            {
                return new Rect(0, top, width, visualLine.Height);
            }

            double textHeight = visualLine.Height - gap.HeightAbove - gap.HeightBelow;
            Rect gapAbove = new Rect(0, top, width, gap.HeightAbove);
            Rect textArea = new Rect(0, gapAbove.Bottom, width, textHeight);
            Rect gapBelow = new Rect(0, textArea.Bottom, width, gap.HeightBelow);

            drawingContext.DrawRectangle(DifferenceBrushes.Gap, null, gapAbove);
            drawingContext.DrawRectangle(DifferenceBrushes.Gap, null, gapBelow);
            return textArea;
        }

        /// <summary>
        /// Draws a symbol after a line's text to show that its line ending differs.
        /// </summary>
        /// <param name="textView">The editor view to draw on.</param>
        /// <param name="drawingContext">The drawing surface.</param>
        /// <param name="visualLine">The line to draw.</param>
        /// <param name="textArea">The part of the line that holds its text, without any gap.</param>
        private static void DrawLineEndingMark(
            TextView textView,
            DrawingContext drawingContext,
            VisualLine visualLine,
            Rect textArea)
        {
            Typeface typeface = new Typeface(
                TextElement.GetFontFamily(textView),
                FontStyles.Normal,
                FontWeights.Bold,
                FontStretches.Normal);

            FormattedText mark = new FormattedText(
                DifferenceMarkerMargin.LineEnding,
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                typeface,
                TextElement.GetFontSize(textView),
                TextElement.GetForeground(textView),
                VisualTreeHelper.GetDpi(textView).PixelsPerDip);

            double lineEnd = visualLine.GetVisualPosition(
                visualLine.VisualLength,
                VisualYPosition.LineTop).X - textView.ScrollOffset.X;

            // Center the symbol, because its font can be taller or shorter than the line.
            double markTop = textArea.Y + ((textArea.Height - mark.Height) / 2);

            drawingContext.DrawRectangle(
                DifferenceBrushes.ChangedCharacters,
                null,
                new Rect(lineEnd, textArea.Y, mark.Width, textArea.Height));

            drawingContext.DrawText(mark, new Point(lineEnd, markTop));
        }

        /// <summary>
        /// Draws the changed characters of one line on top of its line background.
        /// </summary>
        /// <param name="textView">The editor view to draw on.</param>
        /// <param name="drawingContext">The drawing surface.</param>
        /// <param name="visualLine">The line to draw.</param>
        /// <param name="textArea">The part of the line that holds its text, without any gap.</param>
        private void DrawCharacterRanges(
            TextView textView,
            DrawingContext drawingContext,
            VisualLine visualLine,
            Rect textArea)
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
                            new Rect(rectangle.X, textArea.Y, rectangle.Width, textArea.Height));
                    }
                }

                if (range.EndOffset > line.Length)
                {
                    DrawLineEndingMark(textView, drawingContext, visualLine, textArea);
                }
            }
        }
    }
}
