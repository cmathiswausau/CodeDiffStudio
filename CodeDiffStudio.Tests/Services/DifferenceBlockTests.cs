namespace CodeDiffStudio.Tests
{
    /// <summary>
    /// Contains tests for grouping changed lines into difference blocks.
    /// </summary>
    [TestClass]
    public sealed class DifferenceBlockTests
    {
        /// <summary>
        /// Verifies block positions and counts for additions, removals, and consecutive modifications.
        /// </summary>
        /// <param name="originalText">The original text.</param>
        /// <param name="newText">The new text.</param>
        /// <param name="originalStart">The expected original start index.</param>
        /// <param name="originalCount">The expected original line count.</param>
        /// <param name="newStart">The expected new start index.</param>
        /// <param name="newCount">The expected new line count.</param>
        [TestMethod]
        [DataRow("", "A\n", 0, 0, 0, 1)]
        [DataRow("A\n", "", 0, 1, 0, 0)]
        [DataRow("A\n", "X\nA\n", 0, 0, 0, 1)]
        [DataRow("A\n", "A\nX\n", 1, 0, 1, 1)]
        [DataRow("X\nA\n", "A\n", 0, 1, 0, 0)]
        [DataRow("A\nX\n", "A\n", 1, 1, 1, 0)]
        [DataRow("A\nB\n", "A\nX\nB\n", 1, 0, 1, 1)]
        [DataRow("A\nX\nB\n", "A\nB\n", 1, 1, 1, 0)]
        [DataRow("A\nB\nC\nD\n", "A\nX\nY\nD\n", 1, 2, 1, 2)]
        [DataRow("A\nB\n", "X\nY\nZ\n", 0, 2, 0, 3)]
        public void SingleChangeHasExpectedBlock(
            string originalText,
            string newText,
            int originalStart,
            int originalCount,
            int newStart,
            int newCount)
        {
            CodeDiffStudio.Core.FileComparer comparer =
                new CodeDiffStudio.Core.FileComparer();

            CodeDiffStudio.Core.ComparisonResults results =
                comparer.CompareText(originalText, newText);

            Assert.AreEqual(1, results.DifferenceBlocks.Count);

            CodeDiffStudio.Core.DifferenceBlock block =
                results.DifferenceBlocks[0];

            Assert.AreEqual(originalStart, block.OriginalStartIndex);
            Assert.AreEqual(originalCount, block.OriginalLineCount);
            Assert.AreEqual(newStart, block.NewStartIndex);
            Assert.AreEqual(newCount, block.NewLineCount);
        }

        /// <summary>
        /// Verifies that unchanged lines separate blocks and that earlier insertions shift the
        /// new-file position of later blocks.
        /// </summary>
        [TestMethod]
        public void UnchangedLinesSeparateOrderedBlocks()
        {
            CodeDiffStudio.Core.FileComparer comparer =
                new CodeDiffStudio.Core.FileComparer();

            CodeDiffStudio.Core.ComparisonResults results =
                comparer.CompareText(
                    "A\nB\nC\nD\n",
                    "A\nX\nB\nC\nY\n");

            Assert.AreEqual(2, results.DifferenceBlocks.Count);

            CodeDiffStudio.Core.DifferenceBlock first =
                results.DifferenceBlocks[0];

            Assert.AreEqual(1, first.OriginalStartIndex);
            Assert.AreEqual(0, first.OriginalLineCount);
            Assert.AreEqual(1, first.NewStartIndex);
            Assert.AreEqual(1, first.NewLineCount);

            CodeDiffStudio.Core.DifferenceBlock second =
                results.DifferenceBlocks[1];

            Assert.AreEqual(3, second.OriginalStartIndex);
            Assert.AreEqual(1, second.OriginalLineCount);
            Assert.AreEqual(4, second.NewStartIndex);
            Assert.AreEqual(1, second.NewLineCount);

            Assert.AreEqual(2, results.DifferenceCount);
        }

        /// <summary>
        /// Verifies that empty or identical inputs produce no difference blocks.
        /// </summary>
        /// <param name="text">The text used for both inputs.</param>
        [TestMethod]
        [DataRow("")]
        [DataRow("A\nB\n")]
        [DataRow("Café 日本語 😀\r\nLast")]
        public void IdenticalInputsHaveNoBlocks(string text)
        {
            CodeDiffStudio.Core.FileComparer comparer =
                new CodeDiffStudio.Core.FileComparer();

            CodeDiffStudio.Core.ComparisonResults results =
                comparer.CompareText(text, text);

            Assert.AreEqual(0, results.DifferenceBlocks.Count);
            Assert.AreEqual(0, results.DifferenceCount);
            Assert.IsTrue(results.AreIdentical);
        }
    }
}
