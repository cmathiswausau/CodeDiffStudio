namespace CodeDiffStudio.Core
{
    /// <summary>
    /// Describes the encoding used to read a file and its line endings.
    /// </summary>
    public sealed class FileMetadata
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="FileMetadata" /> class.
        /// </summary>
        /// <param name="encodingName">The name of the encoding used to decode the file.</param>
        /// <param name="hasByteOrderMark">
        /// Whether the file begins with a recognized byte-order mark.
        /// </param>
        /// <param name="lineEndingStyle">The line-ending style found in the decoded text.</param>
        /// <exception cref="ArgumentNullException">The encoding name is null.</exception>
        /// <exception cref="ArgumentException">The encoding name is empty or whitespace.</exception>
        public FileMetadata(
            string encodingName,
            bool hasByteOrderMark,
            LineEndingStyle lineEndingStyle)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(encodingName);

            this.EncodingName = encodingName;
            this.HasByteOrderMark = hasByteOrderMark;
            this.LineEndingStyle = lineEndingStyle;
        }

        /// <summary>
        /// Gets the name of the encoding used to decode the file.
        /// </summary>
        public string EncodingName { get; }

        /// <summary>
        /// Gets a value indicating whether a recognized byte-order mark was present.
        /// </summary>
        public bool HasByteOrderMark { get; }

        /// <summary>
        /// Gets the line-ending style found in the decoded text.
        /// </summary>
        public LineEndingStyle LineEndingStyle { get; }
    }
}
