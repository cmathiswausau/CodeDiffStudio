namespace CodeDiffStudio.Tests
{
    /// <summary>
    /// Contains tests for invalid comparison inputs.
    /// </summary>
    [TestClass]
    public sealed class FileComparerValidationTests
    {
        /// <summary>
        /// Verifies that identical text above the line-table limit retains its display rows.
        /// </summary>
        [TestMethod]
        public void IdenticalTextAboveLineTableLimitPreservesDisplayRows()
        {
            CodeDiffStudio.Core.FileComparer comparer =
                new CodeDiffStudio.Core.FileComparer();

            const int lineCount = 1000;
            string text = string.Concat(Enumerable.Repeat("Same line\r\n", lineCount));

            CodeDiffStudio.Core.ComparisonResults results = comparer.CompareText(text, text);

            Assert.IsTrue(results.AreIdentical);
            Assert.AreEqual(lineCount, results.DisplayRows.Count);
            Assert.AreEqual(lineCount, results.DisplayRows[lineCount - 1].OriginalLineNumber);
            Assert.AreEqual(lineCount, results.DisplayRows[lineCount - 1].NewLineNumber);
        }

        /// <summary>
        /// Verifies that line tables at the comparison limit are accepted.
        /// </summary>
        /// <param name="originalCount">The number of original lines.</param>
        /// <param name="newCount">The number of new lines.</param>
        [TestMethod]
        [DataRow(999, 999)]
        [DataRow(499, 1999)]
        [DataRow(1999, 499)]
        public void LineTableAtLimitIsAccepted(
            int originalCount,
            int newCount)
        {
            CodeDiffStudio.Core.FileComparer comparer =
                new CodeDiffStudio.Core.FileComparer();

            string[] originalLines = new string[originalCount];
            string[] newLines = new string[newCount];

            Array.Fill(originalLines, "Same");
            Array.Fill(newLines, "Same");

            CodeDiffStudio.Core.ComparisonResults results =
                comparer.Compare(originalLines, newLines);

            Assert.AreEqual(
                Math.Max(originalCount, newCount),
                results.LineDifferences.Count);

            Assert.AreEqual(
                Math.Abs(originalCount - newCount),
                results.DifferenceCount);
        }

        /// <summary>
        /// Verifies that a null line array identifies the invalid parameter.
        /// </summary>
        /// <param name="useNullOriginal">Whether the original array is the null input.</param>
        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void NullLineArrayIdentifiesParameter(bool useNullOriginal)
        {
            CodeDiffStudio.Core.FileComparer comparer =
                new CodeDiffStudio.Core.FileComparer();

            string[]? originalLines = useNullOriginal
                ? null
                : Array.Empty<string>();

            string[]? newLines = useNullOriginal
                ? Array.Empty<string>()
                : null;

            ArgumentNullException exception =
                Assert.ThrowsExactly<ArgumentNullException>(
                    () => comparer.Compare(originalLines!, newLines!));

            Assert.AreEqual(
                useNullOriginal ? "originalLines" : "newLines",
                exception.ParamName);
        }

        /// <summary>
        /// Verifies that null text identifies the invalid parameter.
        /// </summary>
        /// <param name="useNullOriginal">Whether the original text is the null input.</param>
        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void NullTextIdentifiesParameter(bool useNullOriginal)
        {
            CodeDiffStudio.Core.IFileComparer comparer =
                new CodeDiffStudio.Core.FileComparer();

            string? originalText = useNullOriginal ? null : string.Empty;
            string? newText = useNullOriginal ? string.Empty : null;

            ArgumentNullException exception =
                Assert.ThrowsExactly<ArgumentNullException>(
                    () => comparer.CompareText(originalText!, newText!));

            Assert.AreEqual(
                useNullOriginal ? "originalText" : "newText",
                exception.ParamName);
        }

        /// <summary>
        /// Verifies that comparisons exceeding the line-table limit are rejected.
        /// </summary>
        /// <param name="originalCount">The number of original lines.</param>
        /// <param name="newCount">The number of new lines.</param>
        [TestMethod]
        [DataRow(1000, 999)]
        [DataRow(999, 1000)]
        public void OversizedLineTableIsRejected(
            int originalCount,
            int newCount)
        {
            CodeDiffStudio.Core.FileComparer comparer =
                new CodeDiffStudio.Core.FileComparer();

            string[] originalLines = new string[originalCount];
            string[] newLines = new string[newCount];

            Array.Fill(originalLines, "Original");
            Array.Fill(newLines, "Changed");

            Assert.ThrowsExactly<CodeDiffStudio.Core.ComparisonLimitExceededException>(
                () => comparer.Compare(originalLines, newLines));
        }
    }
}
