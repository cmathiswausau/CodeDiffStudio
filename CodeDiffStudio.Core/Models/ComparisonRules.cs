namespace CodeDiffStudio.Core
{
    /// <summary>
    /// Describes which differences a comparison ignores. With no rule turned on, the comparison is exact.
    /// </summary>
    public sealed class ComparisonRules
    {
        /// <summary>
        /// Gets the rules for an exact comparison, which ignores nothing.
        /// </summary>
        public static ComparisonRules Exact { get; } = new ComparisonRules();

        /// <summary>
        /// Gets a value indicating whether whitespace anywhere in a line is ignored. Line endings
        /// have their own rule.
        /// </summary>
        public bool IgnoreAllWhitespace { get; init; }

        /// <summary>
        /// Gets a value indicating whether uppercase and lowercase letters count as equal.
        /// </summary>
        public bool IgnoreCase { get; init; }

        /// <summary>
        /// Gets a value indicating whether whitespace at the start and end of a line is ignored.
        /// Line endings have their own rule.
        /// </summary>
        public bool IgnoreLeadingAndTrailingWhitespace { get; init; }

        /// <summary>
        /// Gets a value indicating whether different kinds of line endings (CRLF, LF and CR) count
        /// as equal.
        /// </summary>
        public bool IgnoreLineEndings { get; init; }

        /// <summary>
        /// Gets a value indicating whether a line ending at the end of only one file is ignored.
        /// </summary>
        public bool IgnoreMissingFinalLineEnding { get; init; }
    }
}
