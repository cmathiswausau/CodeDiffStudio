namespace CodeDiffStudio.Tests
{
    /// <summary>
    /// Contains tests for mapping comparison results to display rows.
    /// </summary>
    [TestClass]
    public sealed class DisplayRowTests
    {
        /// <summary>
        /// Verifies source line positions and gaps in display order.
        /// </summary>
        /// <param name="originalText">The original text.</param>
        /// <param name="newText">The new text.</param>
        /// <param name="originalLines">
        /// Expected original line numbers, with zero representing a gap.
        /// </param>
        /// <param name="newLines">Expected new line numbers, with zero representing a gap.</param>
        [TestMethod]
        [DataRow("", "", new int[] { }, new int[] { })]
        [DataRow("", "A\n", new int[] { 0 }, new int[] { 1 })]
        [DataRow("A\n", "", new int[] { 1 }, new int[] { 0 })]
        [DataRow("A\nB\n", "A\nB\n", new int[] { 1, 2 }, new int[] { 1, 2 })]
        [DataRow("A\nB\n", "A\nX\nB\n", new int[] { 1, 0, 2 }, new int[] { 1, 2, 3 })]
        [DataRow("A\nX\nB\n", "A\nB\n", new int[] { 1, 2, 3 }, new int[] { 1, 0, 2 })]
        [DataRow("A\n", "X\nA\n", new int[] { 0, 1 }, new int[] { 1, 2 })]
        [DataRow("A\n", "A\nX\n", new int[] { 1, 0 }, new int[] { 1, 2 })]
        [DataRow("A\nB\n", "A\nX\n", new int[] { 1, 2 }, new int[] { 1, 2 })]
        [DataRow("A\nA\n", "A\nX\nA\n", new int[] { 1, 0, 2 }, new int[] { 1, 2, 3 })]
        public void ComparisonProducesExpectedDisplayRows(
            string originalText,
            string newText,
            int[] originalLines,
            int[] newLines)
        {
            CodeDiffStudio.Core.FileComparer comparer =
                new CodeDiffStudio.Core.FileComparer();

            CodeDiffStudio.Core.ComparisonResults results =
                comparer.CompareText(originalText, newText);

            Assert.AreEqual(originalLines.Length, results.DisplayRows.Count);
            Assert.AreEqual(newLines.Length, results.DisplayRows.Count);

            for (int index = 0; index < results.DisplayRows.Count; index++)
            {
                int? expectedOriginal = originalLines[index] == 0
                    ? null
                    : originalLines[index];

                int? expectedNew = newLines[index] == 0
                    ? null
                    : newLines[index];

                Assert.AreEqual(
                    expectedOriginal,
                    results.DisplayRows[index].OriginalLineNumber);

                Assert.AreEqual(
                    expectedNew,
                    results.DisplayRows[index].NewLineNumber);
            }
        }
    }
}
