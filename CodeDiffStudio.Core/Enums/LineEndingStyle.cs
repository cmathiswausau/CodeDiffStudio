namespace CodeDiffStudio.Core
{
    /// <summary>
    /// Identifies the line endings present in loaded text.
    /// </summary>
    public enum LineEndingStyle
    {
        /// <summary>
        /// The text contains no line endings.
        /// </summary>
        None,

        /// <summary>
        /// The text uses line-feed endings.
        /// </summary>
        LF,

        /// <summary>
        /// The text uses carriage-return and line-feed endings.
        /// </summary>
        CRLF,

        /// <summary>
        /// The text uses carriage-return endings.
        /// </summary>
        CR,

        /// <summary>
        /// The text contains more than one line-ending style.
        /// </summary>
        Mixed,
    }
}
