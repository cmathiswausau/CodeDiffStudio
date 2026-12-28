using CodeDiffStudio.Core;

namespace CodeDiffStudio
{
    /// <summary>
    /// Describes a file's encoding and line endings in words.
    /// </summary>
    internal static class FileMetadataDisplay
    {
        /// <summary>
        /// Gets the encoding, byte-order mark and line endings as one line of text.
        /// </summary>
        /// <param name="metadata">The metadata captured when the file was read.</param>
        /// <returns>The text to show, such as "UTF-8 · No BOM · CRLF line endings".</returns>
        internal static string GetDisplayText(FileMetadata metadata)
        {
            string encoding = GetEncodingText(metadata.EncodingName);
            string byteOrderMark = metadata.HasByteOrderMark ? "BOM" : "No BOM";
            string lineEndings = GetLineEndingText(metadata.LineEndingStyle);

            return $"{encoding} · {byteOrderMark} · {lineEndings}";
        }

        /// <summary>
        /// Gets the familiar name of an encoding.
        /// </summary>
        /// <param name="encodingName">The encoding name that .NET uses, such as "utf-16BE".</param>
        /// <returns>The familiar name, or the .NET name when there is no other.</returns>
        private static string GetEncodingText(string encodingName)
        {
            switch (encodingName)
            {
                case "utf-8":
                    return "UTF-8";

                case "utf-16":
                    return "UTF-16 LE";

                case "utf-16BE":
                    return "UTF-16 BE";

                case "utf-32":
                    return "UTF-32 LE";

                case "utf-32BE":
                    return "UTF-32 BE";

                default:
                    return encodingName;
            }
        }

        /// <summary>
        /// Gets the words for a line-ending style.
        /// </summary>
        /// <param name="style">The line-ending style found in the file.</param>
        /// <returns>The words to show.</returns>
        private static string GetLineEndingText(LineEndingStyle style)
        {
            switch (style)
            {
                case LineEndingStyle.None:
                    return "No line endings";

                case LineEndingStyle.Mixed:
                    return "Mixed line endings";

                default:
                    return $"{style} line endings";
            }
        }
    }
}
