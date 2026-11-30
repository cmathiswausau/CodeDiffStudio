namespace CodeDiffStudio.Tests
{
    /// <summary>
    /// Contains tests for character ranges within modified lines.
    /// </summary>
    [TestClass]
    public sealed class CharacterDifferenceTests
    {
        /// <summary>
        /// Verifies the positions and lengths of a single changed range.
        /// </summary>
        /// <param name="originalText">The original text.</param>
        /// <param name="newText">The new text.</param>
        /// <param name="originalStart">The expected original start.</param>
        /// <param name="originalLength">The expected original length.</param>
        /// <param name="newStart">The expected new start.</param>
        /// <param name="newLength">The expected new length.</param>
        [TestMethod]
        [DataRow("Hello Chris", "Hello Kris", 6, 2, 6, 1)]
        [DataRow("abc", "aXbc", 1, 0, 1, 1)]
        [DataRow("aXbc", "abc", 1, 1, 1, 0)]
        [DataRow("abc", "Xabc", 0, 0, 0, 1)]
        [DataRow("abc", "abcX", 3, 0, 3, 1)]
        [DataRow("abcX", "abc", 3, 1, 3, 0)]
        [DataRow("abc", "XYZ", 0, 3, 0, 3)]
        [DataRow("A\r\n", "A\n", 1, 1, 1, 0)]
        [DataRow("😀a", "😀b", 2, 1, 2, 1)]
        public void ModifiedLineHasExpectedCharacterRange(
            string originalText,
            string newText,
            int originalStart,
            int originalLength,
            int newStart,
            int newLength)
        {
            CodeDiffStudio.Core.FileComparer comparer =
                new CodeDiffStudio.Core.FileComparer();

            CodeDiffStudio.Core.ComparisonResults results =
                comparer.CompareText(originalText, newText);

            Assert.AreEqual(1, results.LineDifferences.Count);

            CodeDiffStudio.Core.LineDifference line =
                results.LineDifferences[0];

            Assert.AreEqual(
                CodeDiffStudio.Core.DifferenceType.Modified,
                line.DifferenceType);

            Assert.AreEqual(1, line.CharacterDifferences.Count);

            CodeDiffStudio.Core.CharacterDifference difference =
                line.CharacterDifferences[0];

            Assert.AreEqual(originalStart, difference.OriginalStartIndex);
            Assert.AreEqual(originalLength, difference.OriginalLength);
            Assert.AreEqual(newStart, difference.NewStartIndex);
            Assert.AreEqual(newLength, difference.NewLength);
        }

        /// <summary>
        /// Verifies that matching text separates ordered character ranges.
        /// </summary>
        [TestMethod]
        public void MatchingTextSeparatesCharacterRanges()
        {
            CodeDiffStudio.Core.FileComparer comparer =
                new CodeDiffStudio.Core.FileComparer();

            CodeDiffStudio.Core.ComparisonResults results =
                comparer.CompareText("aXbYc", "aPbQc");

            IReadOnlyList<CodeDiffStudio.Core.CharacterDifference> differences =
                results.LineDifferences[0].CharacterDifferences;

            Assert.AreEqual(2, differences.Count);

            Assert.AreEqual(1, differences[0].OriginalStartIndex);
            Assert.AreEqual(1, differences[0].OriginalLength);
            Assert.AreEqual(1, differences[0].NewStartIndex);
            Assert.AreEqual(1, differences[0].NewLength);

            Assert.AreEqual(3, differences[1].OriginalStartIndex);
            Assert.AreEqual(1, differences[1].OriginalLength);
            Assert.AreEqual(3, differences[1].NewStartIndex);
            Assert.AreEqual(1, differences[1].NewLength);
        }

        /// <summary>
        /// Verifies that unchanged, added, and removed lines have no character ranges.
        /// </summary>
        /// <param name="originalText">The original text.</param>
        /// <param name="newText">The new text.</param>
        [TestMethod]
        [DataRow("A\n", "A\n")]
        [DataRow("", "A\n")]
        [DataRow("A\n", "")]
        public void NonModifiedLinesHaveNoCharacterRanges(
            string originalText,
            string newText)
        {
            CodeDiffStudio.Core.FileComparer comparer =
                new CodeDiffStudio.Core.FileComparer();

            CodeDiffStudio.Core.ComparisonResults results =
                comparer.CompareText(originalText, newText);

            Assert.AreEqual(1, results.LineDifferences.Count);
            Assert.AreEqual(
                0,
                results.LineDifferences[0].CharacterDifferences.Count);
        }

        /// <summary>
        /// Verifies that long lines use a bounded-memory range while preserving matching prefixes
        /// and suffixes.
        /// </summary>
        /// <param name="originalMiddle">The original changed middle.</param>
        /// <param name="newMiddle">The new changed middle.</param>
        [TestMethod]
        [DataRow("X", "Y")]
        [DataRow("", "X")]
        [DataRow("X", "")]
        [DataRow("XsameY", "PsameQ")]
        public void LongModifiedLinesUseFallbackRange(
            string originalMiddle,
            string newMiddle)
        {
            string prefix = new string('a', 25_000);
            string suffix = new string('b', 25_000);

            CodeDiffStudio.Core.FileComparer comparer =
                new CodeDiffStudio.Core.FileComparer();

            CodeDiffStudio.Core.ComparisonResults results =
                comparer.CompareText(
                    prefix + originalMiddle + suffix,
                    prefix + newMiddle + suffix);

            Assert.AreEqual(1, results.LineDifferences.Count);

            CodeDiffStudio.Core.LineDifference line =
                results.LineDifferences[0];

            Assert.AreEqual(
                CodeDiffStudio.Core.DifferenceType.Modified,
                line.DifferenceType);

            Assert.AreEqual(1, line.CharacterDifferences.Count);

            CodeDiffStudio.Core.CharacterDifference difference =
                line.CharacterDifferences[0];

            Assert.AreEqual(prefix.Length, difference.OriginalStartIndex);
            Assert.AreEqual(originalMiddle.Length, difference.OriginalLength);
            Assert.AreEqual(prefix.Length, difference.NewStartIndex);
            Assert.AreEqual(newMiddle.Length, difference.NewLength);
        }
    }
}
