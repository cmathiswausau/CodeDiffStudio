namespace CodeDiffStudio.Core
{
    /// <summary>
    /// Compares files and returns their differences.
    /// </summary>
    public class FileComparer : IFileComparer
    {
        /// <summary>
        /// Compares lines while preserving matches after insertions and removals.
        /// </summary>
        /// <param name="originalLines">The lines from the original file.</param>
        /// <param name="newLines">The lines from the new file.</param>
        /// <param name="cancellationToken">The token used to request cancellation.</param>
        /// <returns>The completed comparison results.</returns>
        /// <exception cref="OperationCanceledException">
        /// Cancellation was requested before the comparison completed.
        /// </exception>
        /// <exception cref="ArgumentNullException">Either line array is null.</exception>
        public ComparisonResults Compare(
            string[] originalLines,
            string[] newLines,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(originalLines);
            ArgumentNullException.ThrowIfNull(newLines);
            cancellationToken.ThrowIfCancellationRequested();

            ComparisonResults results = new ComparisonResults();

            int[,] matchingLineTable = this.BuildMatchingLineTable(
                originalLines,
                newLines,
                cancellationToken);

            int originalIndex = 0;
            int newIndex = 0;

            while (originalIndex < originalLines.Length ||
                newIndex < newLines.Length)
            {
                cancellationToken.ThrowIfCancellationRequested();

                LineDifference lineDifference = new LineDifference();

                if (originalIndex >= originalLines.Length)
                {
                    lineDifference.DifferenceType = DifferenceType.Added;
                }
                else if (newIndex >= newLines.Length)
                {
                    lineDifference.DifferenceType = DifferenceType.Removed;
                }
                else if (originalLines[originalIndex] == newLines[newIndex])
                {
                    lineDifference.DifferenceType = DifferenceType.Unchanged;
                }
                else if (matchingLineTable[originalIndex, newIndex] ==
                    matchingLineTable[originalIndex + 1, newIndex + 1])
                {
                    lineDifference.DifferenceType = DifferenceType.Modified;
                }
                else if (matchingLineTable[originalIndex, newIndex + 1] >
                    matchingLineTable[originalIndex + 1, newIndex])
                {
                    lineDifference.DifferenceType = DifferenceType.Added;
                }
                else
                {
                    lineDifference.DifferenceType = DifferenceType.Removed;
                }

                if (lineDifference.DifferenceType != DifferenceType.Added)
                {
                    lineDifference.OriginalLineNumber = originalIndex + 1;
                    lineDifference.OriginalText = originalLines[originalIndex];
                    originalIndex++;
                }

                if (lineDifference.DifferenceType != DifferenceType.Removed)
                {
                    lineDifference.NewLineNumber = newIndex + 1;
                    lineDifference.NewText = newLines[newIndex];
                    newIndex++;
                }

                if (lineDifference.DifferenceType == DifferenceType.Modified)
                {
                    lineDifference.CharacterDifferences =
                        this.BuildCharacterDifferences(
                            originalLines[lineDifference.OriginalLineNumber - 1],
                            newLines[lineDifference.NewLineNumber - 1],
                            cancellationToken);
                }

                results.LineDifferences.Add(lineDifference);
            }

            results.DifferenceBlocks = this.BuildDifferenceBlocks(
                results.LineDifferences,
                cancellationToken);

            results.DisplayRows = this.BuildDisplayRows(
                results.LineDifferences,
                cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();
            return results;
        }

        /// <summary>
        /// Compares file text while preserving differences in line endings.
        /// </summary>
        /// <param name="originalText">The text from the original file.</param>
        /// <param name="newText">The text from the new file.</param>
        /// <param name="cancellationToken">The token used to request cancellation.</param>
        /// <returns>The completed comparison results.</returns>
        /// <exception cref="OperationCanceledException">
        /// Cancellation was requested before the comparison completed.
        /// </exception>
        /// <exception cref="ArgumentNullException">Either text input is null.</exception>
        public ComparisonResults CompareText(
            string originalText,
            string newText,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(originalText);
            ArgumentNullException.ThrowIfNull(newText);

            cancellationToken.ThrowIfCancellationRequested();

            string[] originalLines = this.SplitLinesWithEndings(
                originalText,
                cancellationToken);

            if (string.Equals(originalText, newText, StringComparison.Ordinal))
            {
                ComparisonResults results = new ComparisonResults();

                for (int index = 0; index < originalLines.Length; index++)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    results.LineDifferences.Add(new LineDifference
                    {
                        DifferenceType = DifferenceType.Unchanged,
                        OriginalLineNumber = index + 1,
                        NewLineNumber = index + 1,
                        OriginalText = originalLines[index],
                        NewText = originalLines[index],
                    });
                }

                results.DisplayRows = this.BuildDisplayRows(
                    results.LineDifferences,
                    cancellationToken);

                cancellationToken.ThrowIfCancellationRequested();
                return results;
            }

            string[] newLines = this.SplitLinesWithEndings(
                newText,
                cancellationToken);

            return this.Compare(originalLines, newLines, cancellationToken);
        }

        /// <summary>
        /// Finds ordered changed UTF-16 ranges within two lines.
        /// </summary>
        /// <param name="originalText">The original line text.</param>
        /// <param name="newText">The new line text.</param>
        /// <param name="cancellationToken">The token used to request cancellation.</param>
        /// <returns>The consecutive changed ranges.</returns>
        /// <exception cref="OperationCanceledException">
        /// Cancellation was requested before comparison completed.
        /// </exception>
        private IReadOnlyList<CharacterDifference> BuildCharacterDifferences(
            string originalText,
            string newText,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            const long maximumMatchingCells = 1_000_000;

            long matchingCells =
                ((long)originalText.Length + 1) *
                ((long)newText.Length + 1);

            if (matchingCells > maximumMatchingCells)
            {
                return this.BuildCharacterFallback(
                    originalText,
                    newText,
                    cancellationToken);
            }

            int[,] matchingTable = this.BuildMatchingCharacterTable(
                originalText,
                newText,
                cancellationToken);

            List<CharacterDifference> differences =
                new List<CharacterDifference>();

            int originalIndex = 0;
            int newIndex = 0;

            while (originalIndex < originalText.Length ||
                newIndex < newText.Length)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (originalIndex < originalText.Length &&
                    newIndex < newText.Length &&
                    originalText[originalIndex] == newText[newIndex])
                {
                    originalIndex++;
                    newIndex++;
                    continue;
                }

                int originalStartIndex = originalIndex;
                int newStartIndex = newIndex;

                while (originalIndex < originalText.Length ||
                    newIndex < newText.Length)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    if (originalIndex < originalText.Length &&
                        newIndex < newText.Length &&
                        originalText[originalIndex] == newText[newIndex])
                    {
                        break;
                    }

                    if (originalIndex >= originalText.Length)
                    {
                        newIndex++;
                    }
                    else if (newIndex >= newText.Length)
                    {
                        originalIndex++;
                    }
                    else if (matchingTable[originalIndex, newIndex + 1] >
                        matchingTable[originalIndex + 1, newIndex])
                    {
                        newIndex++;
                    }
                    else
                    {
                        originalIndex++;
                    }
                }

                differences.Add(new CharacterDifference(
                    originalStartIndex,
                    originalIndex - originalStartIndex,
                    newStartIndex,
                    newIndex - newStartIndex));
            }

            cancellationToken.ThrowIfCancellationRequested();
            return differences.AsReadOnly();
        }

        /// <summary>
        /// Finds one changed range without allocating a matching table.
        /// </summary>
        /// <param name="originalText">The original line text.</param>
        /// <param name="newText">The new line text.</param>
        /// <param name="cancellationToken">The token used to request cancellation.</param>
        /// <returns>
        /// One range excluding the matching prefix and suffix, or an empty collection for identical text.
        /// </returns>
        /// <exception cref="OperationCanceledException">
        /// Cancellation was requested before comparison completed.
        /// </exception>
        private IReadOnlyList<CharacterDifference> BuildCharacterFallback(
            string originalText,
            string newText,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            int startIndex = 0;

            while (startIndex < originalText.Length &&
                startIndex < newText.Length &&
                originalText[startIndex] == newText[startIndex])
            {
                cancellationToken.ThrowIfCancellationRequested();
                startIndex++;
            }

            int originalEnd = originalText.Length;
            int newEnd = newText.Length;

            while (originalEnd > startIndex &&
                newEnd > startIndex &&
                originalText[originalEnd - 1] == newText[newEnd - 1])
            {
                cancellationToken.ThrowIfCancellationRequested();
                originalEnd--;
                newEnd--;
            }

            cancellationToken.ThrowIfCancellationRequested();

            if (originalEnd == startIndex && newEnd == startIndex)
            {
                return Array.Empty<CharacterDifference>();
            }

            return Array.AsReadOnly(new[]
            {
                new CharacterDifference(
                    startIndex,
                    originalEnd - startIndex,
                    startIndex,
                    newEnd - startIndex),
            });
        }

        /// <summary>
        /// Groups consecutive changed lines into ordered difference blocks.
        /// </summary>
        /// <param name="lineDifferences">The ordered comparison lines.</param>
        /// <param name="cancellationToken">The token used to request cancellation.</param>
        /// <returns>The ordered difference blocks.</returns>
        /// <exception cref="OperationCanceledException">
        /// Cancellation was requested before grouping completed.
        /// </exception>
        private IReadOnlyList<DifferenceBlock> BuildDifferenceBlocks(
            IReadOnlyList<LineDifference> lineDifferences,
            CancellationToken cancellationToken)
        {
            List<DifferenceBlock> blocks = new List<DifferenceBlock>();
            int originalIndex = 0;
            int newIndex = 0;
            int originalStartIndex = 0;
            int newStartIndex = 0;
            int originalLineCount = 0;
            int newLineCount = 0;

            foreach (LineDifference line in lineDifferences)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (line.DifferenceType == DifferenceType.Unchanged)
                {
                    if (originalLineCount > 0 || newLineCount > 0)
                    {
                        blocks.Add(new DifferenceBlock(
                            originalStartIndex,
                            originalLineCount,
                            newStartIndex,
                            newLineCount));

                        originalLineCount = 0;
                        newLineCount = 0;
                    }

                    originalIndex++;
                    newIndex++;
                }
                else
                {
                    if (originalLineCount == 0 && newLineCount == 0)
                    {
                        originalStartIndex = originalIndex;
                        newStartIndex = newIndex;
                    }

                    if (line.DifferenceType != DifferenceType.Added)
                    {
                        originalLineCount++;
                        originalIndex++;
                    }

                    if (line.DifferenceType != DifferenceType.Removed)
                    {
                        newLineCount++;
                        newIndex++;
                    }
                }
            }

            cancellationToken.ThrowIfCancellationRequested();

            if (originalLineCount > 0 || newLineCount > 0)
            {
                blocks.Add(new DifferenceBlock(
                    originalStartIndex,
                    originalLineCount,
                    newStartIndex,
                    newLineCount));
            }

            return blocks.AsReadOnly();
        }

        /// <summary>
        /// Maps ordered comparison lines to aligned display rows.
        /// </summary>
        /// <param name="lineDifferences">The ordered comparison lines.</param>
        /// <param name="cancellationToken">The token used to request cancellation.</param>
        /// <returns>The rows in display order.</returns>
        /// <exception cref="OperationCanceledException">
        /// Cancellation was requested before mapping completed.
        /// </exception>
        private IReadOnlyList<DisplayRow> BuildDisplayRows(
            IReadOnlyList<LineDifference> lineDifferences,
            CancellationToken cancellationToken)
        {
            List<DisplayRow> rows = new List<DisplayRow>();

            foreach (LineDifference line in lineDifferences)
            {
                cancellationToken.ThrowIfCancellationRequested();

                int? originalLineNumber = null;
                int? newLineNumber = null;

                if (line.DifferenceType != DifferenceType.Added)
                {
                    originalLineNumber = line.OriginalLineNumber;
                }

                if (line.DifferenceType != DifferenceType.Removed)
                {
                    newLineNumber = line.NewLineNumber;
                }

                rows.Add(new DisplayRow(
                    originalLineNumber,
                    newLineNumber));
            }

            cancellationToken.ThrowIfCancellationRequested();
            return rows.AsReadOnly();
        }

        /// <summary>
        /// Builds the table of remaining matching UTF-16 code units.
        /// </summary>
        /// <param name="originalText">The original line text.</param>
        /// <param name="newText">The new line text.</param>
        /// <param name="cancellationToken">The token used to request cancellation.</param>
        /// <returns>The table of matching code-unit counts.</returns>
        /// <exception cref="OperationCanceledException">
        /// Cancellation was requested before matching completed.
        /// </exception>
        private int[,] BuildMatchingCharacterTable(
            string originalText,
            string newText,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            int[,] matchingTable =
                new int[originalText.Length + 1, newText.Length + 1];

            for (int originalIndex = originalText.Length - 1;
                originalIndex >= 0;
                originalIndex--)
            {
                cancellationToken.ThrowIfCancellationRequested();

                for (int newIndex = newText.Length - 1;
                    newIndex >= 0;
                    newIndex--)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    if (originalText[originalIndex] == newText[newIndex])
                    {
                        matchingTable[originalIndex, newIndex] =
                            1 + matchingTable[originalIndex + 1, newIndex + 1];
                    }
                    else
                    {
                        matchingTable[originalIndex, newIndex] = Math.Max(
                            matchingTable[originalIndex + 1, newIndex],
                            matchingTable[originalIndex, newIndex + 1]);
                    }
                }
            }

            cancellationToken.ThrowIfCancellationRequested();
            return matchingTable;
        }

        /// <summary>
        /// Builds the table of remaining matching line counts.
        /// </summary>
        /// <param name="originalLines">The lines from the original file.</param>
        /// <param name="newLines">The lines from the new file.</param>
        /// <param name="cancellationToken">The token used to request cancellation.</param>
        /// <returns>The table of matching line counts.</returns>
        private int[,] BuildMatchingLineTable(
            string[] originalLines,
            string[] newLines,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            const long maximumMatchingCells = 1_000_000;

            long matchingCells =
                ((long)originalLines.Length + 1) *
                ((long)newLines.Length + 1);

            if (matchingCells > maximumMatchingCells)
            {
                throw new ComparisonLimitExceededException();
            }

            int[,] matchingLineTable =
                new int[originalLines.Length + 1, newLines.Length + 1];

            for (int originalIndex = originalLines.Length - 1;
                originalIndex >= 0;
                originalIndex--)
            {
                cancellationToken.ThrowIfCancellationRequested();

                for (int newIndex = newLines.Length - 1;
                    newIndex >= 0;
                    newIndex--)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    if (originalLines[originalIndex] == newLines[newIndex])
                    {
                        matchingLineTable[originalIndex, newIndex] =
                            1 + matchingLineTable[originalIndex + 1, newIndex + 1];
                    }
                    else
                    {
                        matchingLineTable[originalIndex, newIndex] = Math.Max(
                            matchingLineTable[originalIndex + 1, newIndex],
                            matchingLineTable[originalIndex, newIndex + 1]);
                    }
                }
            }

            return matchingLineTable;
        }

        /// <summary>
        /// Splits text into lines, keeping each line ending attached.
        /// </summary>
        /// <param name="text">The text to split into lines.</param>
        /// <param name="cancellationToken">The token used to request cancellation.</param>
        /// <returns>The lines with their original line endings.</returns>
        private string[] SplitLinesWithEndings(
            string text,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            List<string> lines = new List<string>();
            int lineStart = 0;

            for (int index = 0; index < text.Length; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (text[index] == '\r' || text[index] == '\n')
                {
                    if (text[index] == '\r' &&
                        index + 1 < text.Length &&
                        text[index + 1] == '\n')
                    {
                        index++;
                    }

                    int lineLength = index - lineStart + 1;
                    string line = text.Substring(lineStart, lineLength);

                    lines.Add(line);
                    lineStart = index + 1;
                }
            }

            if (lineStart < text.Length)
            {
                lines.Add(text.Substring(lineStart));
            }

            cancellationToken.ThrowIfCancellationRequested();
            return lines.ToArray();
        }
    }
}
