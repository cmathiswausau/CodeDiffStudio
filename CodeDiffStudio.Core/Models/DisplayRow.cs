namespace CodeDiffStudio.Core
{
    /// <summary>
    /// Maps an aligned display row to its source line numbers.
    /// </summary>
    public sealed class DisplayRow
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DisplayRow" /> class.
        /// </summary>
        /// <param name="originalLineNumber">
        /// The one-based original line number, or null for a gap.
        /// </param>
        /// <param name="newLineNumber">The one-based new line number, or null for a gap.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// A supplied line number is less than one.
        /// </exception>
        /// <exception cref="ArgumentException">Both source line numbers are null.</exception>
        public DisplayRow(int? originalLineNumber, int? newLineNumber)
        {
            if (originalLineNumber.HasValue)
            {
                ArgumentOutOfRangeException.ThrowIfLessThan(
                    originalLineNumber.Value,
                    1);
            }

            if (newLineNumber.HasValue)
            {
                ArgumentOutOfRangeException.ThrowIfLessThan(
                    newLineNumber.Value,
                    1);
            }

            if (!originalLineNumber.HasValue && !newLineNumber.HasValue)
            {
                throw new ArgumentException(
                    "A display row must reference at least one source line.");
            }

            this.OriginalLineNumber = originalLineNumber;
            this.NewLineNumber = newLineNumber;
        }

        /// <summary>
        /// Gets the one-based new line number, or null for a gap.
        /// </summary>
        public int? NewLineNumber { get; }

        /// <summary>
        /// Gets the one-based original line number, or null for a gap.
        /// </summary>
        public int? OriginalLineNumber { get; }
    }
}
