namespace CodeDiffStudio.Tests
{
    /// <summary>
    /// Contains tests for invalid comparison inputs.
    /// </summary>
    [TestClass]
    public sealed class FileComparerValidationTests
    {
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
    }
}
