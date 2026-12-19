using System.Globalization;

namespace CodeDiffStudio.Core
{
    /// <summary>
    /// Indicates that a decoded line exceeds the supported length.
    /// </summary>
    public sealed class TextFileLineLengthLimitExceededException : System.IO.IOException
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="TextFileLineLengthLimitExceededException" /> class.
        /// </summary>
        /// <param name="lineNumber">The one-based number of the oversized line.</param>
        public TextFileLineLengthLimitExceededException(int lineNumber)
            : base(string.Format(
                CultureInfo.InvariantCulture,
                "Line {0} exceeds the {1:N0} UTF-16 code-unit limit. Choose a file with shorter lines.",
                lineNumber,
                ComparisonLimits.MaximumLineLength))
        {
        }
    }
}
