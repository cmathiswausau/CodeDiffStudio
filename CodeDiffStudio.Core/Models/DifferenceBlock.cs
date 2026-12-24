namespace CodeDiffStudio.Core
{
    /// <summary>
    /// Describes a consecutive group of changed lines.
    /// </summary>
    public sealed class DifferenceBlock
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DifferenceBlock" /> class.
        /// </summary>
        /// <param name="originalStartIndex">The zero-based starting position in the original file.</param>
        /// <param name="originalLineCount">The number of original lines in the block.</param>
        /// <param name="newStartIndex">The zero-based starting position in the new file.</param>
        /// <param name="newLineCount">The number of new lines in the block.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// A starting position or line count is negative.
        /// </exception>
        /// <exception cref="ArgumentException">Both line counts are zero.</exception>
        public DifferenceBlock(
            int originalStartIndex,
            int originalLineCount,
            int newStartIndex,
            int newLineCount)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(originalStartIndex);
            ArgumentOutOfRangeException.ThrowIfNegative(originalLineCount);
            ArgumentOutOfRangeException.ThrowIfNegative(newStartIndex);
            ArgumentOutOfRangeException.ThrowIfNegative(newLineCount);

            if (originalLineCount == 0 && newLineCount == 0)
            {
                throw new ArgumentException(
                    "A difference block must contain at least one changed line.");
            }

            this.OriginalStartIndex = originalStartIndex;
            this.OriginalLineCount = originalLineCount;
            this.NewStartIndex = newStartIndex;
            this.NewLineCount = newLineCount;
        }

        /// <summary>
        /// Gets the zero-based starting position in the new file.
        /// </summary>
        public int NewStartIndex { get; }

        /// <summary>
        /// Gets the number of new lines in the block.
        /// </summary>
        public int NewLineCount { get; }

        /// <summary>
        /// Gets the zero-based starting position in the original file.
        /// </summary>
        public int OriginalStartIndex { get; }

        /// <summary>
        /// Gets the number of original lines in the block.
        /// </summary>
        public int OriginalLineCount { get; }
    }
}
