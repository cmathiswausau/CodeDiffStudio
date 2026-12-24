namespace CodeDiffStudio.Core
{
    /// <summary>
    /// Contains a file's path, text, and metadata from a successful read.
    /// </summary>
    public sealed class FileSnapshot
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="FileSnapshot" /> class.
        /// </summary>
        /// <param name="filePath">The path of the file that was read.</param>
        /// <param name="text">The text read from the file.</param>
        /// <param name="metadata">The metadata captured during the read.</param>
        /// <exception cref="ArgumentNullException">The file path, text, or metadata is null.</exception>
        /// <exception cref="ArgumentException">The file path is empty or whitespace.</exception>
        public FileSnapshot(
            string filePath,
            string text,
            FileMetadata metadata)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
            ArgumentNullException.ThrowIfNull(text);
            ArgumentNullException.ThrowIfNull(metadata);

            this.FilePath = filePath;
            this.Text = text;
            this.Metadata = metadata;
        }

        /// <summary>
        /// Gets the path of the file that was read.
        /// </summary>
        public string FilePath { get; }

        /// <summary>
        /// Gets the metadata captured during the read.
        /// </summary>
        public FileMetadata Metadata { get; }

        /// <summary>
        /// Gets the text read from the file.
        /// </summary>
        public string Text { get; }
    }
}
