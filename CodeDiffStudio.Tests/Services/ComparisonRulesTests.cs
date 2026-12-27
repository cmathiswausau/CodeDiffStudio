using System.Globalization;

namespace CodeDiffStudio.Tests
{
    /// <summary>
    /// Contains tests for comparing text while ignoring whitespace, case or line endings.
    /// </summary>
    [TestClass]
    public sealed class ComparisonRulesTests
    {
        /// <summary>
        /// Verifies that no rule is turned on by default.
        /// </summary>
        [TestMethod]
        public void RulesAreExactByDefault()
        {
            Assert.IsFalse(ComparisonRules.Exact.IgnoreAllWhitespace);
            Assert.IsFalse(ComparisonRules.Exact.IgnoreCase);
            Assert.IsFalse(ComparisonRules.Exact.IgnoreLeadingAndTrailingWhitespace);
            Assert.IsFalse(ComparisonRules.Exact.IgnoreLineEndings);
            Assert.IsFalse(ComparisonRules.Exact.IgnoreMissingFinalLineEnding);
        }

        /// <summary>
        /// Verifies that exact rules still report every kind of ignorable difference.
        /// </summary>
        /// <param name="originalText">The original text.</param>
        /// <param name="newText">The new text.</param>
        [TestMethod]
        [DataRow(" a", "a")]
        [DataRow("a b", "ab")]
        [DataRow("a", "A")]
        [DataRow("a\r\n", "a\n")]
        [DataRow("a\n", "a")]
        public void ExactRulesReportEveryDifference(string originalText, string newText)
        {
            ComparisonResults results =
                new FileComparer().CompareText(originalText, newText, ComparisonRules.Exact);

            Assert.IsFalse(results.AreIdentical);
            Assert.IsFalse(results.AreEqualUnderRules);
            Assert.AreEqual(1, results.DifferenceCount);
        }

        /// <summary>
        /// Verifies what each rule ignores, and that it ignores nothing else.
        /// </summary>
        /// <param name="rule">The letters of the rules to turn on: T, W, C, L and F.</param>
        /// <param name="originalText">The original text.</param>
        /// <param name="newText">The new text.</param>
        /// <param name="expectedEqual">Whether the texts are equal under the rules.</param>
        [TestMethod]
        [DataRow("T", "  a b\t\n", "a b\n", true)]
        [DataRow("T", "a", "a  ", true)]
        [DataRow("T", "   \n", "\n", true)]
        [DataRow("T", "a  b", "a b", false)]
        [DataRow("T", "a", "A", false)]
        [DataRow("T", "a \r\n", "a\n", false)]
        [DataRow("T", "a \n", "a", false)]
        [DataRow("W", " a\tb = c \n", "ab=c\n", true)]
        [DataRow("W", "a\u00A0b\u3000c", "abc", true)]
        [DataRow("W", "a", "A", false)]
        [DataRow("W", "a \r\n", "a\n", false)]
        [DataRow("C", "Hello\n", "hELLO\n", true)]
        [DataRow("C", "a", "a ", false)]
        [DataRow("C", "a\r\n", "A\n", false)]
        [DataRow("L", "a\r\nb\rc\n", "a\nb\nc\r\n", true)]
        [DataRow("L", "a\nb\n", "a\nb", false)]
        [DataRow("L", "a\r\nb\r\n", "a\nb", false)]
        [DataRow("F", "a\nb\n", "a\nb", true)]
        [DataRow("F", "a\r\nb", "a\r\nb\r\n", true)]
        [DataRow("F", "a\r\nb", "a\nb\n", false)]
        [DataRow("F", "a\r\n", "a\n", false)]
        [DataRow("F", "a\n\n", "a\n", false)]
        [DataRow("F", "a \n", "a", false)]
        [DataRow("LF", "a\r\nb", "a\nb\n", true)]
        [DataRow("TF", "a \n", "a", true)]
        [DataRow("L", "a \r\n", "a\n", false)]
        [DataRow("L", "a\n", "A\n", false)]
        [DataRow("L", "a\n\n", "a\n", false)]
        [DataRow("TL", " a\r\nb \n", "a\nb\r", true)]
        [DataRow("TL", "a  b\r\n", "a b\n", false)]
        [DataRow("TC", " Ab\n", "aB \n", true)]
        [DataRow("WC", "A = B\n", "a=b\n", true)]
        [DataRow("CL", "A\r\n", "a\n", true)]
        [DataRow("TW", " a b ", "ab", true)]
        [DataRow("TWCLF", " A = B \r\nc\r", "a=b\nC", true)]
        [DataRow("TWCLF", "a=b\r\n", "a=c\n", false)]
        public void RulesIgnoreOnlyTheirOwnDifferences(
            string rule,
            string originalText,
            string newText,
            bool expectedEqual)
        {
            ComparisonResults results =
                new FileComparer().CompareText(originalText, newText, CreateRules(rule));

            Assert.AreEqual(expectedEqual, results.AreEqualUnderRules);
            Assert.IsFalse(results.AreIdentical);
            Assert.AreEqual(expectedEqual, results.DifferenceBlocks.Count == 0);
        }

        /// <summary>
        /// Verifies case matching for letters outside English.
        /// </summary>
        /// <param name="originalText">The original text.</param>
        /// <param name="newText">The new text.</param>
        /// <param name="expectedEqual">Whether the texts are equal when case is ignored.</param>
        [TestMethod]
        [DataRow("CAFÉ", "café", true)]
        [DataRow("ПРИВЕТ", "привет", true)]
        [DataRow("ΣΑΣ", "σας", true)]
        [DataRow("😀 日本語 A", "😀 日本語 a", true)]
        [DataRow("\U00010400", "\U00010428", true)]
        [DataRow("é", "e", false)]
        [DataRow("é", "e\u0301", false)]
        [DataRow("ß", "SS", false)]
        public void IgnoreCaseHandlesUnicode(
            string originalText,
            string newText,
            bool expectedEqual)
        {
            ComparisonResults results =
                new FileComparer().CompareText(originalText, newText, CreateRules("C"));

            Assert.AreEqual(expectedEqual, results.AreEqualUnderRules);
        }

        /// <summary>
        /// Verifies that Windows language settings do not change case matching. In Turkish, the
        /// capital of i is not I.
        /// </summary>
        /// <param name="cultureName">The language setting to compare under.</param>
        [TestMethod]
        [DataRow("en-US")]
        [DataRow("tr-TR")]
        [DataRow("az-Latn-AZ")]
        public void IgnoreCaseGivesSameAnswerInEveryLanguage(string cultureName)
        {
            CultureInfo previousCulture = CultureInfo.CurrentCulture;

            try
            {
                CultureInfo.CurrentCulture = new CultureInfo(cultureName);
                FileComparer comparer = new FileComparer();

                Assert.IsTrue(
                    comparer.CompareText("FILE", "file", CreateRules("C")).AreEqualUnderRules);
                Assert.IsFalse(
                    comparer.CompareText("İ", "i", CreateRules("C")).AreEqualUnderRules);
                Assert.IsFalse(
                    comparer.CompareText("ı", "I", CreateRules("C")).AreEqualUnderRules);
            }
            finally
            {
                CultureInfo.CurrentCulture = previousCulture;
            }
        }

        /// <summary>
        /// Verifies that ignored lines keep their own text and line numbers beside a real change.
        /// </summary>
        [TestMethod]
        public void IgnoredLinesKeepTheirTextAndLineNumbers()
        {
            ComparisonResults results = new FileComparer().CompareText(
                "First\r\n  Second\r\nOld\r\n",
                "Added\nfirst\nsecond  \nNew\n",
                CreateRules("TCL"));

            Assert.AreEqual(4, results.LineDifferences.Count);
            Assert.AreEqual(2, results.DifferenceCount);
            Assert.AreEqual(2, results.DifferenceBlocks.Count);
            Assert.IsFalse(results.AreEqualUnderRules);

            Assert.AreEqual(DifferenceType.Added, results.LineDifferences[0].DifferenceType);
            Assert.AreEqual(DifferenceType.Modified, results.LineDifferences[3].DifferenceType);

            LineDifference second = results.LineDifferences[2];
            Assert.AreEqual(DifferenceType.Unchanged, second.DifferenceType);
            Assert.AreEqual(2, second.OriginalLineNumber);
            Assert.AreEqual("  Second\r\n", second.OriginalText);
            Assert.AreEqual(3, second.NewLineNumber);
            Assert.AreEqual("second  \n", second.NewText);
            Assert.AreEqual(0, second.CharacterDifferences.Count);
            Assert.AreEqual(2, results.DisplayRows[2].OriginalLineNumber);
            Assert.AreEqual(3, results.DisplayRows[2].NewLineNumber);
        }

        /// <summary>
        /// Verifies that a last line without an ending still matches when the other file continues.
        /// </summary>
        [TestMethod]
        public void MissingFinalLineEndingMatchesLineBeforeAddedLine()
        {
            ComparisonResults results =
                new FileComparer().CompareText("a\nb", "a\nb\nc\n", CreateRules("F"));

            Assert.AreEqual(1, results.DifferenceCount);
            Assert.AreEqual(DifferenceType.Unchanged, results.LineDifferences[1].DifferenceType);
            Assert.AreEqual(DifferenceType.Added, results.LineDifferences[2].DifferenceType);
        }

        /// <summary>
        /// Verifies that only real changes inside a changed line are marked, at their positions in
        /// the original text.
        /// </summary>
        /// <param name="rule">The letters of the rules to turn on: T, W, C, L and F.</param>
        /// <param name="originalText">The original line, with changed characters in brackets.</param>
        /// <param name="newText">The new line, with changed characters in brackets.</param>
        [TestMethod]
        [DataRow("T", "    total = [1];\n", "total = [2];  \n")]
        [DataRow("W", "x  =  [1] ;", "x=[2];")]
        [DataRow("W", "[a]  [b]", "[x] [y]")]
        [DataRow("W", "[a] [b]", "[xy]")]
        [DataRow("W", "a b ", "ab[c]")]
        [DataRow("C", "Return [1]", "return [2]")]
        [DataRow("L", "a[b]\r\n", "a[c]\n")]
        [DataRow("L", "a[b\n]", "a[c]")]
        [DataRow("F", "a[b]\n", "a[c]")]
        [DataRow("F", "a[b\r]\n", "a[c]\n")]
        [DataRow("T", "a[b]  [\r]\n", "a[c]\n")]
        [DataRow("TWCLF", "\tIF ( A == [1] )\r\n", "if(a==[2])\n")]
        public void IgnoredDifferencesAreNotMarkedInsideChangedLines(
            string rule,
            string originalText,
            string newText)
        {
            ComparisonResults results = new FileComparer().CompareText(
                RemoveBrackets(originalText),
                RemoveBrackets(newText),
                CreateRules(rule));

            Assert.AreEqual(1, results.LineDifferences.Count);

            LineDifference line = results.LineDifferences[0];
            Assert.AreEqual(DifferenceType.Modified, line.DifferenceType);

            string markedOriginal = line.OriginalText!;
            string markedNew = line.NewText!;

            // Work from the end so earlier positions stay correct.
            foreach (CharacterDifference difference in line.CharacterDifferences.Reverse())
            {
                markedOriginal = AddBrackets(
                    markedOriginal,
                    difference.OriginalStartIndex,
                    difference.OriginalLength);
                markedNew = AddBrackets(
                    markedNew,
                    difference.NewStartIndex,
                    difference.NewLength);
            }

            Assert.AreEqual(originalText, markedOriginal);
            Assert.AreEqual(newText, markedNew);
        }

        /// <summary>
        /// Verifies that a line too long for the character table marks only its real change.
        /// </summary>
        [TestMethod]
        public void LongChangedLineMarksOnlyRealChange()
        {
            string originalText = "  " + new string('a', 25_000) + "X" + new string('b', 25_000);
            string newText = new string('A', 25_000) + "Y" + new string('B', 25_000);

            ComparisonResults results =
                new FileComparer().CompareText(originalText, newText, CreateRules("TC"));

            Assert.AreEqual(1, results.LineDifferences[0].CharacterDifferences.Count);

            CharacterDifference difference = results.LineDifferences[0].CharacterDifferences[0];
            Assert.AreEqual(25_002, difference.OriginalStartIndex);
            Assert.AreEqual(1, difference.OriginalLength);
            Assert.AreEqual(25_000, difference.NewStartIndex);
            Assert.AreEqual(1, difference.NewLength);
        }

        /// <summary>
        /// Verifies that exactly equal text is reported as identical whichever rules are on.
        /// </summary>
        /// <param name="rule">The letters of the rules to turn on: T, W, C, L and F.</param>
        [TestMethod]
        [DataRow("")]
        [DataRow("C")]
        [DataRow("TWCLF")]
        public void ExactlyEqualTextIsIdentical(string rule)
        {
            ComparisonResults results =
                new FileComparer().CompareText(" A\r\nb", " A\r\nb", CreateRules(rule));

            Assert.IsTrue(results.AreIdentical);
            Assert.IsTrue(results.AreEqualUnderRules);
        }

        /// <summary>
        /// Verifies that comparing lines directly follows the rules.
        /// </summary>
        [TestMethod]
        public void LineComparisonFollowsRules()
        {
            string[] originalLines = { " One", "Two" };
            string[] newLines = { "one", "2" };

            ComparisonResults results =
                new FileComparer().Compare(originalLines, newLines, CreateRules("TC"));

            Assert.AreEqual(1, results.DifferenceCount);
            Assert.AreEqual(" One", originalLines[0]);
        }

        /// <summary>
        /// Verifies that missing rules are rejected.
        /// </summary>
        [TestMethod]
        public void NullRulesAreRejected()
        {
            ComparisonRules? rules = null;

            Assert.ThrowsExactly<ArgumentNullException>(
                () => new FileComparer().CompareText("a", "a", rules!));
            Assert.ThrowsExactly<ArgumentNullException>(
                () => new FileComparer().Compare(new[] { "a" }, new[] { "a" }, rules!));
        }

        /// <summary>
        /// Verifies that the line limit still applies when rules are on.
        /// </summary>
        [TestMethod]
        public void LineLimitAppliesWithRules()
        {
            string originalText = new string('\n', 5_001);
            string newText = new string('\r', 5_001);

            Assert.ThrowsExactly<ComparisonLimitExceededException>(
                () => new FileComparer().CompareText(originalText, newText, CreateRules("TWCLF")));
        }

        /// <summary>
        /// Verifies that a comparison with rules stops when it is cancelled partway through.
        /// </summary>
        [TestMethod]
        public void CancellationStopsComparisonWithRules()
        {
            string originalText = string.Concat(Enumerable.Repeat(new string('a', 990) + "\n", 1000));
            string newText = string.Concat(Enumerable.Repeat(new string('b', 990) + "\n", 1000));

            using CancellationTokenSource cancellationSource = new CancellationTokenSource();
            cancellationSource.CancelAfter(50);

            Assert.ThrowsExactly<OperationCanceledException>(
                () => new FileComparer().CompareText(
                    originalText,
                    newText,
                    CreateRules("TWCLF"),
                    cancellationSource.Token));
        }

        /// <summary>
        /// Puts brackets around part of a line.
        /// </summary>
        /// <param name="text">The line.</param>
        /// <param name="start">The position of the first character inside the brackets.</param>
        /// <param name="length">The number of characters inside the brackets.</param>
        /// <returns>The line with brackets, or the same line when the length is zero.</returns>
        private static string AddBrackets(string text, int start, int length)
        {
            return length == 0
                ? text
                : text.Insert(start + length, "]").Insert(start, "[");
        }

        /// <summary>
        /// Creates rules from a short list of letters.
        /// </summary>
        /// <param name="letters">
        /// T for leading and trailing whitespace, W for all whitespace, C for case, L for line endings,
        /// F for a missing final line ending.
        /// </param>
        /// <returns>The rules.</returns>
        private static ComparisonRules CreateRules(string letters)
        {
            return new ComparisonRules
            {
                IgnoreAllWhitespace = letters.Contains('W'),
                IgnoreCase = letters.Contains('C'),
                IgnoreLeadingAndTrailingWhitespace = letters.Contains('T'),
                IgnoreLineEndings = letters.Contains('L'),
                IgnoreMissingFinalLineEnding = letters.Contains('F'),
            };
        }

        /// <summary>
        /// Removes the brackets that mark expected changes.
        /// </summary>
        /// <param name="text">The marked line.</param>
        /// <returns>The line without brackets.</returns>
        private static string RemoveBrackets(string text)
        {
            return text.Replace("[", string.Empty).Replace("]", string.Empty);
        }
    }
}
