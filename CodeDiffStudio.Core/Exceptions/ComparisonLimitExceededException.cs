namespace CodeDiffStudio.Core
{
    /// <summary>
    /// Indicates that the selected inputs exceed the comparison size limit.
    /// </summary>
    public sealed class ComparisonLimitExceededException : Exception
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ComparisonLimitExceededException" /> class.
        /// </summary>
        public ComparisonLimitExceededException()
            : base(
                "The selected files contain too many lines to compare. " +
                "Choose files with fewer lines.")
        {
        }
    }
}
