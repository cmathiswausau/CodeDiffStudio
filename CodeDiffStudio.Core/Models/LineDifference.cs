namespace CodeDiffStudio.Core
{
    /// <summary>
    /// Represents a difference between two lines.
    /// </summary>
    public sealed class LineDifference
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="LineDifference" /> class.
        /// </summary>
        /// <param name="differenceType">The type of difference.</param>
        /// <param name="originalLineNumber">
        /// The one-based line number in the first file, or zero when the line was added.
        /// </param>
        /// <param name="originalText">The line text in the first file, or null when the line was added.</param>
        /// <param name="newLineNumber">
        /// The one-based line number in the second file, or zero when the line was removed.
        /// </param>
        /// <param name="newText">The line text in the second file, or null when the line was removed.</param>
        /// <param name="characterDifferences">
        /// The ordered character differences for a modified line, or null for none.
        /// </param>
        /// <exception cref="ArgumentOutOfRangeException">A line number is negative.</exception>
        public LineDifference(
            DifferenceType differenceType,
            int originalLineNumber,
            string? originalText,
            int newLineNumber,
            string? newText,
            IReadOnlyList<CharacterDifference>? characterDifferences = null)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(originalLineNumber);
            ArgumentOutOfRangeException.ThrowIfNegative(newLineNumber);

            this.DifferenceType = differenceType;
            this.OriginalLineNumber = originalLineNumber;
            this.OriginalText = originalText;
            this.NewLineNumber = newLineNumber;
            this.NewText = newText;
            this.CharacterDifferences =
                characterDifferences ?? Array.Empty<CharacterDifference>();
        }

        /// <summary>
        /// Gets the ordered character differences within this modified line.
        /// </summary>
        public IReadOnlyList<CharacterDifference> CharacterDifferences { get; }

        /// <summary>
        /// Gets the type of difference.
        /// </summary>
        public DifferenceType DifferenceType { get; }

        /// <summary>
        /// Gets the line number in the second file.
        /// </summary>
        public int NewLineNumber { get; }

        /// <summary>
        /// Gets the content of the line in the second file.
        /// </summary>
        public string? NewText { get; }

        /// <summary>
        /// Gets the line number in the first file.
        /// </summary>
        public int OriginalLineNumber { get; }

        /// <summary>
        /// Gets the content of the line in the first file.
        /// </summary>
        public string? OriginalText { get; }
    }
}
