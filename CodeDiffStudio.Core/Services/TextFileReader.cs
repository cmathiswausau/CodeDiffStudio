namespace CodeDiffStudio.Core
{
    /// <summary>
    /// Reads text files without modifying their contents.
    /// </summary>
    public class TextFileReader : ITextFileReader
    {
        /// <summary>
        /// Reads a file and captures its path, text, and metadata.
        /// </summary>
        /// <param name="filePath">The path of the file to read.</param>
        /// <param name="cancellationToken">The token used to request cancellation.</param>
        /// <returns>A task containing the successfully loaded file snapshot.</returns>
        public async Task<FileSnapshot> ReadAsync(
            string filePath,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
            cancellationToken.ThrowIfCancellationRequested();

            using System.IO.FileStream stream = new System.IO.FileStream(
                filePath,
                System.IO.FileMode.Open,
                System.IO.FileAccess.Read,
                System.IO.FileShare.Read,
                4096,
                System.IO.FileOptions.Asynchronous | System.IO.FileOptions.SequentialScan);

            const long maximumFileBytes = 1024 * 1024;

            if (stream.Length > maximumFileBytes)
            {
                throw new TextFileSizeLimitExceededException();
            }

            byte[] header = new byte[4];
            int byteCount = 0;

            while (byteCount < header.Length)
            {
                int bytesRead = await stream.ReadAsync(
                    header.AsMemory(byteCount),
                    cancellationToken);

                if (bytesRead == 0)
                {
                    break;
                }

                byteCount += bytesRead;
            }

            (System.Text.Encoding encoding, int preambleLength) =
            this.GetStrictEncoding(header, byteCount);

            bool hasByteOrderMark = preambleLength > 0;
            stream.Position = preambleLength;

            using System.IO.StreamReader reader = new System.IO.StreamReader(
                stream,
                encoding,
                detectEncodingFromByteOrderMarks: false);
            string text = await reader.ReadToEndAsync(cancellationToken);

            LineEndingStyle lineEndingStyle =
                this.ValidateLinesAndDetectEndings(text, cancellationToken);

            FileMetadata metadata = new FileMetadata(
                reader.CurrentEncoding.WebName,
                hasByteOrderMark,
                lineEndingStyle);

            cancellationToken.ThrowIfCancellationRequested();

            return new FileSnapshot(filePath, text, metadata);
        }

        /// <summary>
        /// Selects a strict decoder and identifies how many BOM bytes to skip.
        /// </summary>
        /// <param name="header">The first bytes of the file.</param>
        /// <param name="byteCount">The number of bytes available in the header.</param>
        /// <returns>The decoder and the length of the detected BOM.</returns>
        private (System.Text.Encoding Encoding, int PreambleLength) GetStrictEncoding(
            byte[] header,
            int byteCount)
        {
            if (byteCount >= 4)
            {
                if (header[0] == 0x00 && header[1] == 0x00 &&
                    header[2] == 0xFE && header[3] == 0xFF)
                {
                    return (new System.Text.UTF32Encoding(true, false, true), 4);
                }

                if (header[0] == 0xFF && header[1] == 0xFE &&
                    header[2] == 0x00 && header[3] == 0x00)
                {
                    return (new System.Text.UTF32Encoding(false, false, true), 4);
                }
            }

            if (byteCount >= 3 &&
                header[0] == 0xEF && header[1] == 0xBB && header[2] == 0xBF)
            {
                return (new System.Text.UTF8Encoding(false, true), 3);
            }

            if (byteCount >= 2)
            {
                if (header[0] == 0xFE && header[1] == 0xFF)
                {
                    return (new System.Text.UnicodeEncoding(true, false, true), 2);
                }

                if (header[0] == 0xFF && header[1] == 0xFE)
                {
                    return (new System.Text.UnicodeEncoding(false, false, true), 2);
                }
            }

            return (new System.Text.UTF8Encoding(false, true), 0);
        }

        /// <summary>
        /// Validates decoded line lengths and identifies the line-ending styles present in text.
        /// </summary>
        /// <param name="text">The decoded file text.</param>
        /// <param name="cancellationToken">The token used to request cancellation.</param>
        /// <returns>The line-ending style, including mixed or no endings.</returns>
        /// <exception cref="OperationCanceledException">
        /// Cancellation was requested before scanning completed.
        /// </exception>
        /// <exception cref="TextFileLineLengthLimitExceededException">
        /// A decoded line exceeds the supported length.
        /// </exception>
        private LineEndingStyle ValidateLinesAndDetectEndings(
            string text,
            CancellationToken cancellationToken)
        {
            const int maximumLineLength = 65_536;
            LineEndingStyle detectedStyle = LineEndingStyle.None;
            int lineStart = 0;
            int lineNumber = 1;

            for (int index = 0; index < text.Length; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                LineEndingStyle currentStyle;

                if (text[index] == '\r')
                {
                    if (index + 1 < text.Length && text[index + 1] == '\n')
                    {
                        currentStyle = LineEndingStyle.CRLF;
                        index++;
                    }
                    else
                    {
                        currentStyle = LineEndingStyle.CR;
                    }
                }
                else if (text[index] == '\n')
                {
                    currentStyle = LineEndingStyle.LF;
                }
                else
                {
                    if (index - lineStart >= maximumLineLength)
                    {
                        throw new TextFileLineLengthLimitExceededException(lineNumber);
                    }

                    continue;
                }

                lineStart = index + 1;
                lineNumber++;

                if (detectedStyle == LineEndingStyle.None)
                {
                    detectedStyle = currentStyle;
                }
                else if (detectedStyle != currentStyle)
                {
                    detectedStyle = LineEndingStyle.Mixed;
                }
            }

            cancellationToken.ThrowIfCancellationRequested();
            return detectedStyle;
        }
    }
}
