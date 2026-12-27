namespace CodeDiffStudio.Core
{
    /// <summary>
    /// Contains the results of a comparison.
    /// </summary>
    public sealed class ComparisonResults
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ComparisonResults" /> class.
        /// </summary>
        /// <param name="lineDifferences">The line differences in comparison order.</param>
        /// <param name="differenceBlocks">The ordered difference blocks, or null for none.</param>
        /// <param name="displayRows">The aligned display rows, or null for none.</param>
        /// <exception cref="ArgumentNullException">The line differences are null.</exception>
        public ComparisonResults(
            IReadOnlyList<LineDifference> lineDifferences,
            IReadOnlyList<DifferenceBlock>? differenceBlocks = null,
            IReadOnlyList<DisplayRow>? displayRows = null)
        {
            ArgumentNullException.ThrowIfNull(lineDifferences);

            this.LineDifferences = lineDifferences.ToArray().AsReadOnly();
            this.DifferenceBlocks =
                (differenceBlocks ?? Array.Empty<DifferenceBlock>()).ToArray().AsReadOnly();
            this.DisplayRows =
                (displayRows ?? Array.Empty<DisplayRow>()).ToArray().AsReadOnly();
        }

        /// <summary>
        /// Gets a value indicating whether no differences remain under the rules used. The text may
        /// still differ in ways the rules ignore; see <see cref="AreIdentical" />.
        /// </summary>
        public bool AreEqualUnderRules
        {
            get
            {
                return this.DifferenceCount == 0;
            }
        }

        /// <summary>
        /// Gets a value indicating whether the compared text is exactly equal, with nothing ignored.
        /// </summary>
        public bool AreIdentical
        {
            get
            {
                foreach (LineDifference line in this.LineDifferences)
                {
                    if (line.DifferenceType != DifferenceType.Unchanged ||
                        line.OriginalText != line.NewText)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        /// <summary>
        /// Gets the ordered groups of consecutive changed lines produced by the comparison.
        /// </summary>
        public IReadOnlyList<DifferenceBlock> DifferenceBlocks { get; }

        /// <summary>
        /// Gets the number of differences found in the comparison.
        /// </summary>
        public int DifferenceCount
        {
            get
            {
                int differenceCount = 0;

                foreach (LineDifference lineDifference in this.LineDifferences)
                {
                    if (lineDifference.DifferenceType != DifferenceType.Unchanged)
                    {
                        differenceCount++;
                    }
                }

                return differenceCount;
            }
        }

        /// <summary>
        /// Gets the aligned rows in display order, with null source line numbers representing gaps.
        /// </summary>
        public IReadOnlyList<DisplayRow> DisplayRows { get; }

        /// <summary>
        /// Gets the line differences identified in the comparison.
        /// </summary>
        public IReadOnlyList<LineDifference> LineDifferences { get; }
    }
}
