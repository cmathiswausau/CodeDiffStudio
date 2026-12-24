namespace CodeDiffStudio.Core
{
    /// <summary>
    /// Defines the size limits applied when reading and comparing files.
    /// </summary>
    public static class ComparisonLimits
    {
        /// <summary>
        /// The largest table, in cells, that matching the characters of one changed line may use.
        /// Longer lines show a single changed range instead.
        /// </summary>
        public const long MaximumCharacterMatchingCells = 1_000_000;

        /// <summary>
        /// The largest file, in bytes, that the text reader accepts (1 MiB).
        /// </summary>
        public const long MaximumFileBytes = 1024 * 1024;

        /// <summary>
        /// The longest decoded line, in UTF-16 code units, excluding its line ending.
        /// </summary>
        public const int MaximumLineLength = 65_536;

        /// <summary>
        /// The largest table, in cells, that matching the lines of two files may use. It allows
        /// 5,000 lines in each file, plus the table's extra row and column.
        /// </summary>
        public const long MaximumLineMatchingCells = 5_001 * 5_001;
    }
}
