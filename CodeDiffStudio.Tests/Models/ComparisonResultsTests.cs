namespace CodeDiffStudio.Tests
{
    /// <summary>
    /// Contains unit tests for CodeDiff Studio.
    /// </summary>
    [TestClass]
    public sealed class ComparisonResultsTests
    {
        /// <summary>
        /// Verifies that an empty comparison has no differences.
        /// </summary>
        [TestMethod]
        public void EmptyComparisonHasNoDifferences()
        {
            CodeDiffStudio.Core.ComparisonResults results =
                new CodeDiffStudio.Core.ComparisonResults(
                    Array.Empty<CodeDiffStudio.Core.LineDifference>());

            Assert.IsTrue(results.AreIdentical);
            Assert.AreEqual(0, results.DifferenceCount);
        }

        /// <summary>
        /// Verifies that only changed lines count as differences.
        /// </summary>
        [TestMethod]
        public void MixedLinesCountOnlyDifferences()
        {
            CodeDiffStudio.Core.ComparisonResults results =
                new CodeDiffStudio.Core.ComparisonResults(new[]
                {
                    CreateLine(CodeDiffStudio.Core.DifferenceType.Unchanged),
                    CreateLine(CodeDiffStudio.Core.DifferenceType.Added),
                    CreateLine(CodeDiffStudio.Core.DifferenceType.Removed),
                    CreateLine(CodeDiffStudio.Core.DifferenceType.Modified),
                });

            Assert.IsFalse(results.AreIdentical);
            Assert.AreEqual(3, results.DifferenceCount);
        }

        /// <summary>
        /// Verifies that unchanged lines produce no differences.
        /// </summary>
        [TestMethod]
        public void UnchangedLinesHaveNoDifferences()
        {
            CodeDiffStudio.Core.LineDifference line =
                CreateLine(CodeDiffStudio.Core.DifferenceType.Unchanged);

            CodeDiffStudio.Core.ComparisonResults results =
                new CodeDiffStudio.Core.ComparisonResults(new[] { line, line });

            Assert.IsTrue(results.AreIdentical);
            Assert.AreEqual(0, results.DifferenceCount);
        }

        /// <summary>
        /// Creates a line difference with the specified type and no source text.
        /// </summary>
        /// <param name="differenceType">The type of difference.</param>
        /// <returns>The new line difference.</returns>
        private static CodeDiffStudio.Core.LineDifference CreateLine(
            CodeDiffStudio.Core.DifferenceType differenceType)
        {
            return new CodeDiffStudio.Core.LineDifference(differenceType, 0, null, 0, null);
        }
    }
}
