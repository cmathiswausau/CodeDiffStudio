namespace CodeDiffStudio.Tests
{
    /// <summary>
    /// Contains tests for changed-line and difference-block summaries.
    /// </summary>
    [TestClass]
    public sealed class FileComparerSummaryTests
    {
        /// <summary>
        /// Verifies that changed-line counts and grouped-block counts describe the same comparison correctly.
        /// </summary>
        /// <param name="originalText">The original text.</param>
        /// <param name="newText">The new text.</param>
        /// <param name="expectedLines">The expected changed-line count.</param>
        /// <param name="expectedBlocks">The expected difference-block count.</param>
        [TestMethod]
        [DataRow("", "", 0, 0)]
        [DataRow("A\nB\n", "A\nB\n", 0, 0)]
        [DataRow("", "A\nB\n", 2, 1)]
        [DataRow("A\nB\n", "", 2, 1)]
        [DataRow("A\nB\nC\nD\n", "A\nX\nY\nD\n", 2, 1)]
        [DataRow("A\nB\nC\nD\nE\n", "A\nX\nY\nD\nZ\n", 3, 2)]
        public void ComparisonHasExpectedSummary(
            string originalText,
            string newText,
            int expectedLines,
            int expectedBlocks)
        {
            CodeDiffStudio.Core.FileComparer comparer =
                new CodeDiffStudio.Core.FileComparer();

            CodeDiffStudio.Core.ComparisonResults results =
                comparer.CompareText(originalText, newText);

            Assert.AreEqual(expectedLines, results.DifferenceCount);
            Assert.AreEqual(expectedBlocks, results.DifferenceBlocks.Count);
            Assert.AreEqual(expectedBlocks == 0, results.AreIdentical);
        }

        /// <summary>
        /// Verifies that ambiguous repeated-line matches produce the same ordered changes on
        /// repeated comparisons.
        /// </summary>
        [TestMethod]
        public void RepeatedLinesProduceDeterministicResults()
        {
            CodeDiffStudio.Core.FileComparer comparer =
                new CodeDiffStudio.Core.FileComparer();

            string originalText = "A\nB\nA\n";
            string newText = "A\nA\nB\n";

            for (int attempt = 0; attempt < 5; attempt++)
            {
                CodeDiffStudio.Core.ComparisonResults results =
                    comparer.CompareText(originalText, newText);

                Assert.AreEqual(2, results.DifferenceCount);
                Assert.AreEqual(2, results.DifferenceBlocks.Count);
                Assert.AreEqual(4, results.LineDifferences.Count);

                CodeDiffStudio.Core.LineDifference removed =
                    results.LineDifferences[1];

                Assert.AreEqual(
                    CodeDiffStudio.Core.DifferenceType.Removed,
                    removed.DifferenceType);
                Assert.AreEqual(2, removed.OriginalLineNumber);
                Assert.AreEqual("B\n", removed.OriginalText);

                CodeDiffStudio.Core.LineDifference added =
                    results.LineDifferences[3];

                Assert.AreEqual(
                    CodeDiffStudio.Core.DifferenceType.Added,
                    added.DifferenceType);
                Assert.AreEqual(3, added.NewLineNumber);
                Assert.AreEqual("B\n", added.NewText);

                CodeDiffStudio.Core.DifferenceBlock first =
                    results.DifferenceBlocks[0];

                Assert.AreEqual(1, first.OriginalStartIndex);
                Assert.AreEqual(1, first.OriginalLineCount);
                Assert.AreEqual(1, first.NewStartIndex);
                Assert.AreEqual(0, first.NewLineCount);

                CodeDiffStudio.Core.DifferenceBlock second =
                    results.DifferenceBlocks[1];

                Assert.AreEqual(3, second.OriginalStartIndex);
                Assert.AreEqual(0, second.OriginalLineCount);
                Assert.AreEqual(2, second.NewStartIndex);
                Assert.AreEqual(1, second.NewLineCount);
            }
        }
    }
}
