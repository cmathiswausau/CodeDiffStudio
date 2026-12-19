namespace CodeDiffStudio.Core
{
    /// <summary>
    /// Defines read-only access to text files.
    /// </summary>
    public interface ITextFileReader
    {
        /// <summary>
        /// Reads a file and captures its path and text.
        /// </summary>
        /// <param name="filePath">The path of the file to read.</param>
        /// <param name="cancellationToken">The token used to request cancellation.</param>
        /// <returns>A task containing the successfully loaded file snapshot.</returns>
        /// <exception cref="ArgumentException">The file path is empty or contains only whitespace.</exception>
        /// <exception cref="ArgumentNullException">The file path is null.</exception>
        /// <exception cref="System.Text.DecoderFallbackException">
        /// The file contains malformed or incomplete text for its detected encoding.
        /// </exception>
        /// <exception cref="System.IO.IOException">
        /// The file could not be read, including when the file or directory does not exist.
        /// </exception>
        /// <exception cref="TextFileLineLengthLimitExceededException">
        /// A decoded line exceeds <see cref="ComparisonLimits.MaximumLineLength" /> UTF-16 code units,
        /// excluding the line ending.
        /// </exception>
        /// <exception cref="TextFileSizeLimitExceededException">
        /// The file exceeds <see cref="ComparisonLimits.MaximumFileBytes" /> bytes.
        /// </exception>
        /// <exception cref="UnauthorizedAccessException">Access to the file is denied.</exception>
        /// <exception cref="OperationCanceledException">
        /// Cancellation was requested before the read completed.
        /// </exception>
        Task<FileSnapshot> ReadAsync(
            string filePath,
            CancellationToken cancellationToken = default);
    }
}
