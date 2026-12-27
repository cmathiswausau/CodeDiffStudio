namespace CodeDiffStudio.Core
{
    /// <summary>
    /// Defines text comparison without modifying source files.
    /// </summary>
    public interface IFileComparer
    {
        /// <summary>
        /// Compares text exactly, including line endings.
        /// </summary>
        /// <param name="originalText">The original file text.</param>
        /// <param name="newText">The new file text.</param>
        /// <param name="cancellationToken">The token used to request cancellation.</param>
        /// <returns>The completed comparison results.</returns>
        /// <exception cref="OperationCanceledException">
        /// Cancellation was requested before the comparison completed.
        /// </exception>
        /// <exception cref="ArgumentNullException">Either text input is null.</exception>
        ComparisonResults CompareText(
            string originalText,
            string newText,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Compares text while ignoring the differences that the rules turn off.
        /// </summary>
        /// <param name="originalText">The original file text.</param>
        /// <param name="newText">The new file text.</param>
        /// <param name="rules">The differences to ignore.</param>
        /// <param name="cancellationToken">The token used to request cancellation.</param>
        /// <returns>The completed comparison results.</returns>
        /// <exception cref="OperationCanceledException">
        /// Cancellation was requested before the comparison completed.
        /// </exception>
        /// <exception cref="ArgumentNullException">Either text input or the rules are null.</exception>
        ComparisonResults CompareText(
            string originalText,
            string newText,
            ComparisonRules rules,
            CancellationToken cancellationToken = default);
    }
}
