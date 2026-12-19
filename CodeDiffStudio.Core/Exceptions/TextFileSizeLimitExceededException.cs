namespace CodeDiffStudio.Core
{
    /// <summary>
    /// Indicates that a selected file exceeds the text reader's byte limit.
    /// </summary>
    public sealed class TextFileSizeLimitExceededException : System.IO.IOException
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="TextFileSizeLimitExceededException" /> class.
        /// </summary>
        public TextFileSizeLimitExceededException()
            : base(
                $"The file exceeds the {ComparisonLimits.MaximumFileBytes / (1024 * 1024)} MiB size limit. " +
                "Choose a smaller file.")
        {
        }
    }
}
