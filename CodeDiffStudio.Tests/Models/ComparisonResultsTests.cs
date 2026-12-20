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
            ComparisonResults results =
                new ComparisonResults(
                    Array.Empty<LineDifference>());

            Assert.IsTrue(results.AreIdentical);
            Assert.AreEqual(0, results.DifferenceCount);
        }

        /// <summary>
        /// Verifies that only changed lines count as differences.
        /// </summary>
        [TestMethod]
        public void MixedLinesCountOnlyDifferences()
        {
            ComparisonResults results =
                new ComparisonResults(new[]
                {
                    CreateLine(DifferenceType.Unchanged),
                    CreateLine(DifferenceType.Added),
                    CreateLine(DifferenceType.Removed),
                    CreateLine(DifferenceType.Modified),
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
            LineDifference line =
                CreateLine(DifferenceType.Unchanged);

            ComparisonResults results =
                new ComparisonResults(new[] { line, line });

            Assert.IsTrue(results.AreIdentical);
            Assert.AreEqual(0, results.DifferenceCount);
        }

        /// <summary>
        /// Creates a line difference with the specified type and no source text.
        /// </summary>
        /// <param name="differenceType">The type of difference.</param>
        /// <returns>The new line difference.</returns>
        private static LineDifference CreateLine(
            DifferenceType differenceType)
        {
            return new LineDifference(differenceType, 0, null, 0, null);
        }
    }
}
