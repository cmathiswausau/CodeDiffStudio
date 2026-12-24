namespace CodeDiffStudio.Tests
{
    /// <summary>
    /// Contains tests for the comparison cancellation contract.
    /// </summary>
    [TestClass]
    public sealed class FileComparerCancellationTests
    {
        /// <summary>
        /// Verifies that cancelled line comparison does not return a result.
        /// </summary>
        [TestMethod]
        public void CancelledLineComparisonThrowsOperationCanceledException()
        {
            using CancellationTokenSource cancellationSource =
                new CancellationTokenSource();

            cancellationSource.Cancel();

            FileComparer comparer =
                new FileComparer();

            string[] originalLines = { "Original" };
            string[] newLines = { "Changed" };

            Assert.ThrowsExactly<OperationCanceledException>(
                () => comparer.Compare(
                    originalLines,
                    newLines,
                    cancellationSource.Token));
        }

        /// <summary>
        /// Verifies that cancelled text comparison rejects even empty inputs.
        /// </summary>
        [TestMethod]
        public void CancelledTextComparisonThrowsOperationCanceledException()
        {
            using CancellationTokenSource cancellationSource =
                new CancellationTokenSource();

            cancellationSource.Cancel();

            IFileComparer comparer =
                new FileComparer();

            Assert.ThrowsExactly<OperationCanceledException>(
                () => comparer.CompareText(
                    string.Empty,
                    string.Empty,
                    cancellationSource.Token));
        }

        /// <summary>
        /// Verifies that a comparison stops when it is cancelled partway through. These lines take
        /// far longer to compare than the 50 milliseconds before cancellation.
        /// </summary>
        [TestMethod]
        public void CancellationDuringComparisonStopsIt()
        {
            string originalText = string.Concat(Enumerable.Repeat(new string('a', 990) + "\n", 1000));
            string newText = string.Concat(Enumerable.Repeat(new string('b', 990) + "\n", 1000));

            using CancellationTokenSource cancellationSource =
                new CancellationTokenSource();

            FileComparer comparer =
                new FileComparer();

            cancellationSource.CancelAfter(50);

            Assert.ThrowsExactly<OperationCanceledException>(
                () => comparer.CompareText(
                    originalText,
                    newText,
                    cancellationSource.Token));
        }

        /// <summary>
        /// Verifies exact line-ending comparison with an uncancelled token.
        /// </summary>
        [TestMethod]
        public void UncancelledComparisonPreservesLineEndingDifferences()
        {
            using CancellationTokenSource cancellationSource =
                new CancellationTokenSource();

            IFileComparer comparer =
                new FileComparer();

            ComparisonResults results =
                comparer.CompareText(
                    "First\r\nLast",
                    "First\nLast",
                    cancellationSource.Token);

            Assert.IsFalse(results.AreIdentical);
            Assert.AreEqual(1, results.DifferenceCount);
            Assert.AreEqual("First\r\n", results.LineDifferences[0].OriginalText);
            Assert.AreEqual("First\n", results.LineDifferences[0].NewText);
        }
    }
}
