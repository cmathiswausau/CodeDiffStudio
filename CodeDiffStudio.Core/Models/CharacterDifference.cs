namespace CodeDiffStudio.Core
{
    /// <summary>
    /// Describes changed UTF-16 ranges within a pair of compared lines.
    /// </summary>
    public sealed class CharacterDifference
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="CharacterDifference" /> class.
        /// </summary>
        /// <param name="originalStartIndex">
        /// The zero-based UTF-16 starting position in the original line.
        /// </param>
        /// <param name="originalLength">The number of original UTF-16 code units in the range.</param>
        /// <param name="newStartIndex">The zero-based UTF-16 starting position in the new line.</param>
        /// <param name="newLength">The number of new UTF-16 code units in the range.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// A starting position or length is negative.
        /// </exception>
        /// <exception cref="ArgumentException">Both lengths are zero.</exception>
        public CharacterDifference(
            int originalStartIndex,
            int originalLength,
            int newStartIndex,
            int newLength)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(originalStartIndex);
            ArgumentOutOfRangeException.ThrowIfNegative(originalLength);
            ArgumentOutOfRangeException.ThrowIfNegative(newStartIndex);
            ArgumentOutOfRangeException.ThrowIfNegative(newLength);

            if (originalLength == 0 && newLength == 0)
            {
                throw new ArgumentException(
                    "A character difference must contain at least one changed code unit.");
            }

            this.OriginalStartIndex = originalStartIndex;
            this.OriginalLength = originalLength;
            this.NewStartIndex = newStartIndex;
            this.NewLength = newLength;
        }

        /// <summary>
        /// Gets the number of new UTF-16 code units in the range.
        /// </summary>
        public int NewLength { get; }

        /// <summary>
        /// Gets the zero-based UTF-16 starting position in the new line.
        /// </summary>
        public int NewStartIndex { get; }

        /// <summary>
        /// Gets the number of original UTF-16 code units in the range.
        /// </summary>
        public int OriginalLength { get; }

        /// <summary>
        /// Gets the zero-based UTF-16 starting position in the original line.
        /// </summary>
        public int OriginalStartIndex { get; }
    }
}
