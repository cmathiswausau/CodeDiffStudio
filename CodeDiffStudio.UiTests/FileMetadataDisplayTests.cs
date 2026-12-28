using System.IO;
using System.Text;
using CodeDiffStudio.Core;

namespace CodeDiffStudio.UiTests
{
    /// <summary>
    /// Contains tests for the words that describe a file's encoding and line endings.
    /// </summary>
    [TestClass]
    public sealed class FileMetadataDisplayTests
    {
        /// <summary>
        /// Verifies the text for each supported encoding, using real files read by the app's reader.
        /// </summary>
        /// <param name="codePage">The code page of the encoding to write.</param>
        /// <param name="hasMark">Whether the file starts with a byte-order mark.</param>
        /// <param name="expected">The expected text.</param>
        /// <returns>A task that completes when the test finishes.</returns>
        [TestMethod]
        [DataRow(65001, false, "UTF-8 · No BOM · CRLF line endings")]
        [DataRow(65001, true, "UTF-8 · BOM · CRLF line endings")]
        [DataRow(1200, true, "UTF-16 LE · BOM · CRLF line endings")]
        [DataRow(1201, true, "UTF-16 BE · BOM · CRLF line endings")]
        [DataRow(12000, true, "UTF-32 LE · BOM · CRLF line endings")]
        [DataRow(12001, true, "UTF-32 BE · BOM · CRLF line endings")]
        public async Task EncodingIsDescribed(int codePage, bool hasMark, string expected)
        {
            Encoding encoding = Encoding.GetEncoding(codePage);
            byte[] mark = hasMark ? encoding.GetPreamble() : [];
            string path = Path.GetTempFileName();

            try
            {
                File.WriteAllBytes(path, [.. mark, .. encoding.GetBytes("é\r\n")]);
                FileSnapshot snapshot = await new TextFileReader().ReadAsync(path);
                Assert.AreEqual(expected, FileMetadataDisplay.GetDisplayText(snapshot.Metadata));
            }
            finally
            {
                File.Delete(path);
            }
        }

        /// <summary>
        /// Verifies the text for each line-ending style.
        /// </summary>
        /// <param name="style">The line-ending style.</param>
        /// <param name="expected">The expected text.</param>
        [TestMethod]
        [DataRow(LineEndingStyle.None, "UTF-8 · No BOM · No line endings")]
        [DataRow(LineEndingStyle.LF, "UTF-8 · No BOM · LF line endings")]
        [DataRow(LineEndingStyle.CRLF, "UTF-8 · No BOM · CRLF line endings")]
        [DataRow(LineEndingStyle.CR, "UTF-8 · No BOM · CR line endings")]
        [DataRow(LineEndingStyle.Mixed, "UTF-8 · No BOM · Mixed line endings")]
        public void LineEndingsAreDescribed(LineEndingStyle style, string expected)
        {
            FileMetadata metadata = new FileMetadata("utf-8", false, style);
            Assert.AreEqual(expected, FileMetadataDisplay.GetDisplayText(metadata));
        }
    }
}
