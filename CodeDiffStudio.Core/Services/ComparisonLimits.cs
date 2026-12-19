namespace CodeDiffStudio.Core
{
    /// <summary>
    /// Defines the size limits applied when reading and comparing files.
    /// </summary>
    public static class ComparisonLimits
    {
        /// <summary>
        /// The largest file, in bytes, that the text reader accepts (1 MiB).
        /// </summary>
        public const long MaximumFileBytes = 1024 * 1024;

        /// <summary>
        /// The longest decoded line, in UTF-16 code units, excluding its line ending.
        /// </summary>
        public const int MaximumLineLength = 65_536;

        /// <summary>
        /// The largest matching table, in cells, that a comparison may allocate.
        /// </summary>
        public const long MaximumMatchingCells = 1_000_000;
    }
}
