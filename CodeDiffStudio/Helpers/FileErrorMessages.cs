using System.Text;
using CodeDiffStudio.Core;

namespace CodeDiffStudio
{
    /// <summary>
    /// Chooses the advice shown when a file cannot be opened or reloaded.
    /// </summary>
    internal static class FileErrorMessages
    {
        /// <summary>
        /// Gets the advice shown after a file could not be opened or reloaded.
        /// </summary>
        /// <param name="ex">The exception that stopped the operation.</param>
        /// <param name="isRefresh">
        /// <see langword="true" /> when the file was being reloaded by Refresh; otherwise, <see
        /// langword="false" />.
        /// </param>
        /// <returns>The advice to show under the file path.</returns>
        internal static string GetRecoveryInstruction(Exception ex, bool isRefresh)
        {
            return ex switch
            {
                TextFileSizeLimitExceededException or
                TextFileLineLengthLimitExceededException => ex.Message,
                DecoderFallbackException => isRefresh
                    ? "The file contains invalid text for its encoding. Save it as valid UTF-8 in a text editor and press F5, or choose a replacement file."
                    : "The file contains invalid text for its encoding. Save it as valid UTF-8 in a text editor, or choose another file.",
                UnauthorizedAccessException => isRefresh
                    ? "Access was denied. Restore access and press F5, or choose a replacement file."
                    : "Access was denied. Choose another file.",
                _ => isRefresh
                    ? "Press F5 to retry or choose a replacement file."
                    : "Try opening the file again or choose another file.",
            };
        }
    }
}
