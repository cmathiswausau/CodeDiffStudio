namespace CodeDiffStudio.Tests
{
    /// <summary>
    /// Contains source-integrity tests for loading and comparing files.
    /// </summary>
    [TestClass]
    public sealed class ComparisonIntegrityTests
    {
        /// <summary>
        /// Verifies that loading and comparison leave both source files unchanged.
        /// </summary>
        /// <param name="originalText">The original file text.</param>
        /// <param name="newText">The new file text.</param>
        /// <param name="expectedIdentical">Whether the texts should compare identically.</param>
        /// <returns>A task representing the asynchronous test.</returns>
        [TestMethod]
        [DataRow("", "", true)]
        [DataRow("Same\n", "Same\n", true)]
        [DataRow("", "Added\n", false)]
        [DataRow("Removed\n", "", false)]
        [DataRow("A\nB\n", "A\nX\nB\n", false)]
        [DataRow("Café 日本語 😀\r\nLast", "Café 日本語 😀\nLast", false)]
        public async Task ComparisonPreservesBothSourceFiles(
            string originalText,
            string newText,
            bool expectedIdentical)
        {
            string originalPath = Path.Combine(
                Path.GetTempPath(),
                $"{Guid.NewGuid():N}.txt");

            string newPath = Path.Combine(
                Path.GetTempPath(),
                $"{Guid.NewGuid():N}.txt");

            System.Text.Encoding encoding =
                new System.Text.UTF8Encoding(false);

            byte[] originalBytes = encoding.GetBytes(originalText);
            byte[] newBytes = encoding.GetBytes(newText);

            try
            {
                await File.WriteAllBytesAsync(originalPath, originalBytes);
                await File.WriteAllBytesAsync(newPath, newBytes);

                CodeDiffStudio.Core.ITextFileReader reader =
                    new CodeDiffStudio.Core.TextFileReader();

                CodeDiffStudio.Core.FileSnapshot originalSnapshot =
                    await reader.ReadAsync(originalPath);

                CodeDiffStudio.Core.FileSnapshot newSnapshot =
                    await reader.ReadAsync(newPath);

                CodeDiffStudio.Core.IFileComparer comparer =
                    new CodeDiffStudio.Core.FileComparer();

                CodeDiffStudio.Core.ComparisonResults results =
                    comparer.CompareText(
                        originalSnapshot.Text,
                        newSnapshot.Text);

                Assert.AreEqual(expectedIdentical, results.AreIdentical);
                Assert.AreEqual(originalText, originalSnapshot.Text);
                Assert.AreEqual(newText, newSnapshot.Text);

                byte[] remainingOriginalBytes =
                    await File.ReadAllBytesAsync(originalPath);

                byte[] remainingNewBytes =
                    await File.ReadAllBytesAsync(newPath);

                CollectionAssert.AreEqual(
                    originalBytes,
                    remainingOriginalBytes);

                CollectionAssert.AreEqual(
                    newBytes,
                    remainingNewBytes);
            }
            finally
            {
                File.Delete(originalPath);
                File.Delete(newPath);
            }
        }
    }
}
