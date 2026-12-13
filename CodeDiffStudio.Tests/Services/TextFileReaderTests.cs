namespace CodeDiffStudio.Tests
{
    /// <summary>
    /// Contains tests for read-only text file loading.
    /// </summary>
    [TestClass]
    public sealed class TextFileReaderTests
    {
        /// <summary>
        /// Verifies that a cancellation request is passed to the file read.
        /// </summary>
        /// <returns>A task representing the asynchronous test.</returns>
        [TestMethod]
        public async Task CancelledReadThrowsOperationCanceledException()
        {
            string filePath = Path.Combine(
                Path.GetTempPath(),
                $"{Guid.NewGuid():N}.txt");

            try
            {
                await File.WriteAllTextAsync(filePath, "Cancellation fixture");

                using CancellationTokenSource cancellationSource =
                    new CancellationTokenSource();

                cancellationSource.Cancel();

                CodeDiffStudio.Core.ITextFileReader reader =
                    new CodeDiffStudio.Core.TextFileReader();

                await Assert.ThrowsAsync<OperationCanceledException>(
                    () => reader.ReadAsync(
                        filePath,
                        cancellationSource.Token));
            }
            finally
            {
                File.Delete(filePath);
            }
        }

        /// <summary>
        /// Verifies that a file exactly at the 1 MiB cap can be read.
        /// </summary>
        /// <returns>A task representing the asynchronous test.</returns>
        [TestMethod]
        public async Task FileAtSizeLimitCanBeRead()
        {
            string filePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.txt");
            string text = string.Concat(Enumerable.Repeat(new string('a', 254) + "\r\n", 4096));

            try
            {
                await File.WriteAllTextAsync(filePath, text);

                CodeDiffStudio.Core.TextFileReader reader = new CodeDiffStudio.Core.TextFileReader();
                CodeDiffStudio.Core.FileSnapshot snapshot = await reader.ReadAsync(filePath);

                Assert.AreEqual(text, snapshot.Text);
            }
            finally
            {
                File.Delete(filePath);
            }
        }

        /// <summary>
        /// Verifies that a file one byte over the 1 MiB cap is rejected.
        /// </summary>
        /// <returns>A task representing the asynchronous test.</returns>
        [TestMethod]
        public async Task FileOverSizeLimitIsRejected()
        {
            string filePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.txt");
            string text = new string('a', (1024 * 1024) + 1);

            try
            {
                await File.WriteAllTextAsync(filePath, text);

                CodeDiffStudio.Core.TextFileReader reader = new CodeDiffStudio.Core.TextFileReader();
                await Assert.ThrowsExactlyAsync<CodeDiffStudio.Core.TextFileSizeLimitExceededException>(
                    () => reader.ReadAsync(filePath));
            }
            finally
            {
                File.Delete(filePath);
            }
        }

        /// <summary>
        /// Verifies that a line at the limit accepts a CRLF ending and a following line.
        /// </summary>
        /// <returns>A task representing the asynchronous test.</returns>
        [TestMethod]
        public async Task LineAtLengthLimitCanBeRead()
        {
            string filePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.txt");
            string text = new string('a', 65_536) + "\r\nNext line";

            try
            {
                await File.WriteAllTextAsync(filePath, text);

                CodeDiffStudio.Core.TextFileReader reader = new CodeDiffStudio.Core.TextFileReader();
                CodeDiffStudio.Core.FileSnapshot snapshot = await reader.ReadAsync(filePath);

                Assert.AreEqual(text, snapshot.Text);
            }
            finally
            {
                File.Delete(filePath);
            }
        }

        /// <summary>
        /// Verifies that later disk changes do not alter an existing snapshot.
        /// </summary>
        /// <returns>A task representing the asynchronous test.</returns>
        [TestMethod]
        public async Task LoadedSnapshotRetainsTextAfterFileChanges()
        {
            string filePath = Path.Combine(
                Path.GetTempPath(),
                $"{Guid.NewGuid():N}.txt");

            try
            {
                await File.WriteAllTextAsync(filePath, "Original text");

                CodeDiffStudio.Core.ITextFileReader reader =
                    new CodeDiffStudio.Core.TextFileReader();

                CodeDiffStudio.Core.FileSnapshot originalSnapshot =
                    await reader.ReadAsync(filePath);

                await File.WriteAllTextAsync(filePath, "Updated text");

                CodeDiffStudio.Core.FileSnapshot updatedSnapshot =
                    await reader.ReadAsync(filePath);

                Assert.AreEqual("Original text", originalSnapshot.Text);
                Assert.AreEqual("Updated text", updatedSnapshot.Text);
                Assert.AreEqual(filePath, originalSnapshot.FilePath);
                Assert.AreEqual(filePath, updatedSnapshot.FilePath);
            }
            finally
            {
                File.Delete(filePath);
            }
        }

        /// <summary>
        /// Verifies that a missing file produces a file-not-found error.
        /// </summary>
        /// <returns>A task representing the asynchronous test.</returns>
        [TestMethod]
        public async Task MissingFileThrowsFileNotFoundException()
        {
            string filePath = Path.Combine(
                Path.GetTempPath(),
                $"{Guid.NewGuid():N}.txt");

            CodeDiffStudio.Core.ITextFileReader reader =
                new CodeDiffStudio.Core.TextFileReader();

            await Assert.ThrowsExactlyAsync<FileNotFoundException>(
                () => reader.ReadAsync(filePath));
        }

        /// <summary>
        /// Verifies that mixed endings do not hide a later oversized line.
        /// </summary>
        /// <returns>A task representing the asynchronous test.</returns>
        [TestMethod]
        public async Task OversizedLineAfterMixedEndingsIsRejected()
        {
            string filePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.txt");
            string text = "First\r\nSecond\n" + new string('a', 65_535) + "😀";

            try
            {
                await File.WriteAllTextAsync(filePath, text);

                CodeDiffStudio.Core.TextFileReader reader = new CodeDiffStudio.Core.TextFileReader();
                var exception =
                    await Assert.ThrowsExactlyAsync<CodeDiffStudio.Core.TextFileLineLengthLimitExceededException>(
                        () => reader.ReadAsync(filePath));

                StringAssert.Contains(exception.Message, "Line 3");
            }
            finally
            {
                File.Delete(filePath);
            }
        }

        /// <summary>
        /// Verifies that supported byte-order marks identify the decoding encoding and are excluded
        /// from the loaded text.
        /// </summary>
        /// <param name="codePage">The encoding's numeric identifier.</param>
        /// <param name="expectedName">The expected encoding name.</param>
        /// <param name="text">The text to encode.</param>
        /// <returns>A task representing the asynchronous test.</returns>
        [TestMethod]
        [DataRow(65001, "utf-8", "Café 日本語 😀\r\nLast")]
        [DataRow(1200, "utf-16", "Café 日本語 😀\r\nLast")]
        [DataRow(1201, "utf-16BE", "Café 日本語 😀\r\nLast")]
        [DataRow(12000, "utf-32", "Café 日本語 😀\r\nLast")]
        [DataRow(12001, "utf-32BE", "Café 日本語 😀\r\nLast")]
        [DataRow(65001, "utf-8", "")]
        public async Task ReadingCapturesByteOrderMarkMetadata(
            int codePage,
            string expectedName,
            string text)
        {
            string filePath = Path.Combine(
                Path.GetTempPath(),
                $"{Guid.NewGuid():N}.txt");

            System.Text.Encoding encoding =
                System.Text.Encoding.GetEncoding(codePage);

            byte[] preamble = encoding.GetPreamble();
            byte[] content = encoding.GetBytes(text);
            byte[] originalBytes = new byte[preamble.Length + content.Length];

            Array.Copy(preamble, 0, originalBytes, 0, preamble.Length);
            Array.Copy(
                content,
                0,
                originalBytes,
                preamble.Length,
                content.Length);

            try
            {
                await File.WriteAllBytesAsync(filePath, originalBytes);

                CodeDiffStudio.Core.TextFileReader reader =
                    new CodeDiffStudio.Core.TextFileReader();

                CodeDiffStudio.Core.FileSnapshot snapshot =
                    await reader.ReadAsync(filePath);

                Assert.AreEqual(text, snapshot.Text);
                Assert.AreEqual(expectedName, snapshot.Metadata.EncodingName);
                Assert.IsTrue(snapshot.Metadata.HasByteOrderMark);

                CodeDiffStudio.Core.LineEndingStyle expectedStyle =
                    text.Length == 0
                        ? CodeDiffStudio.Core.LineEndingStyle.None
                        : CodeDiffStudio.Core.LineEndingStyle.CRLF;

                Assert.AreEqual(expectedStyle, snapshot.Metadata.LineEndingStyle);

                byte[] remainingBytes = await File.ReadAllBytesAsync(filePath);

                CollectionAssert.AreEqual(originalBytes, remainingBytes);
            }
            finally
            {
                File.Delete(filePath);
            }
        }

        /// <summary>
        /// Verifies line-ending metadata without changing decoded text.
        /// </summary>
        /// <param name="text">The text to write and read.</param>
        /// <param name="expectedStyle">The expected line-ending style.</param>
        /// <returns>A task representing the asynchronous test.</returns>
        [TestMethod]
        [DataRow("", CodeDiffStudio.Core.LineEndingStyle.None)]
        [DataRow("Plain text", CodeDiffStudio.Core.LineEndingStyle.None)]
        [DataRow("A\nB\n", CodeDiffStudio.Core.LineEndingStyle.LF)]
        [DataRow("A\r\nB\r\n", CodeDiffStudio.Core.LineEndingStyle.CRLF)]
        [DataRow("A\rB\r", CodeDiffStudio.Core.LineEndingStyle.CR)]
        [DataRow("A\r\nB\n", CodeDiffStudio.Core.LineEndingStyle.Mixed)]
        [DataRow("A\rB\n", CodeDiffStudio.Core.LineEndingStyle.Mixed)]
        [DataRow("A\r\nB\r", CodeDiffStudio.Core.LineEndingStyle.Mixed)]
        public async Task ReadingCapturesLineEndingMetadata(
            string text,
            CodeDiffStudio.Core.LineEndingStyle expectedStyle)
        {
            string filePath = Path.Combine(
                Path.GetTempPath(),
                $"{Guid.NewGuid():N}.txt");

            byte[] originalBytes =
                new System.Text.UTF8Encoding(false).GetBytes(text);

            try
            {
                await File.WriteAllBytesAsync(filePath, originalBytes);

                CodeDiffStudio.Core.TextFileReader reader =
                    new CodeDiffStudio.Core.TextFileReader();

                CodeDiffStudio.Core.FileSnapshot snapshot =
                    await reader.ReadAsync(filePath);

                Assert.AreEqual(text, snapshot.Text);
                Assert.AreEqual(expectedStyle, snapshot.Metadata.LineEndingStyle);
                Assert.AreEqual("utf-8", snapshot.Metadata.EncodingName);
                Assert.IsFalse(snapshot.Metadata.HasByteOrderMark);

                byte[] remainingBytes = await File.ReadAllBytesAsync(filePath);

                CollectionAssert.AreEqual(originalBytes, remainingBytes);
            }
            finally
            {
                File.Delete(filePath);
            }
        }

        /// <summary>
        /// Verifies that malformed UTF-8 is rejected during file loading.
        /// </summary>
        /// <param name="invalidByte">An invalid standalone UTF-8 continuation byte.</param>
        /// <returns>A task representing the asynchronous test.</returns>
        [TestMethod]
        [DataRow(0x80)]
        [DataRow(0x81)]
        public async Task ReadingMalformedUtf8ThrowsDecoderFallbackException(int invalidByte)
        {
            string filePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.txt");

            try
            {
                await File.WriteAllBytesAsync(filePath, new byte[] { 0x41, (byte)invalidByte });

                CodeDiffStudio.Core.TextFileReader reader =
                    new CodeDiffStudio.Core.TextFileReader();

                await Assert.ThrowsExactlyAsync<System.Text.DecoderFallbackException>(
                    () => reader.ReadAsync(filePath));
            }
            finally
            {
                File.Delete(filePath);
            }
        }

        /// <summary>
        /// Verifies exact text preservation without changing source bytes.
        /// </summary>
        /// <param name="expectedText">The text to write and read.</param>
        /// <returns>A task representing the asynchronous test.</returns>
        [TestMethod]
        [DataRow("")]
        [DataRow("Café 日本語 😀")]
        [DataRow("First\r\nSecond\nThird\rLast")]
        [DataRow("First\r\nSecond\r\n")]
        public async Task ReadingPreservesTextAndSourceBytes(string expectedText)
        {
            string filePath = Path.Combine(
                Path.GetTempPath(),
                $"{Guid.NewGuid():N}.txt");

            byte[] originalBytes =
                new System.Text.UTF8Encoding(false).GetBytes(expectedText);

            try
            {
                await File.WriteAllBytesAsync(filePath, originalBytes);

                CodeDiffStudio.Core.ITextFileReader reader =
                    new CodeDiffStudio.Core.TextFileReader();

                CodeDiffStudio.Core.FileSnapshot snapshot =
                    await reader.ReadAsync(filePath);
                byte[] remainingBytes = await File.ReadAllBytesAsync(filePath);

                Assert.AreEqual(filePath, snapshot.FilePath);
                Assert.AreEqual(expectedText, snapshot.Text);
                CollectionAssert.AreEqual(originalBytes, remainingBytes);
            }
            finally
            {
                File.Delete(filePath);
            }
        }

        /// <summary>
        /// Verifies that a file ending in an incomplete character is rejected.
        /// </summary>
        /// <param name="hexBytes">The file bytes written as hexadecimal pairs.</param>
        /// <returns>A task representing the asynchronous test.</returns>
        [TestMethod]

        // UTF-8 without a BOM
        [DataRow("41E282")]

        // UTF-8 with a BOM
        [DataRow("EFBBBF41E282")]

        // UTF-16 little-endian
        [DataRow("FFFE410042")]

        // UTF-16 big-endian
        [DataRow("FEFF004100")]

        // UTF-32 little-endian
        [DataRow("FFFE000041000000420000")]

        // UTF-32 big-endian
        [DataRow("0000FEFF00000041000000")]
        public async Task ReadingTruncatedTextThrowsDecoderFallbackException(string hexBytes)
        {
            string filePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.txt");

            try
            {
                await File.WriteAllBytesAsync(filePath, Convert.FromHexString(hexBytes));

                CodeDiffStudio.Core.TextFileReader reader =
                    new CodeDiffStudio.Core.TextFileReader();

                await Assert.ThrowsExactlyAsync<System.Text.DecoderFallbackException>(
                    () => reader.ReadAsync(filePath));
            }
            finally
            {
                File.Delete(filePath);
            }
        }
    }
}
