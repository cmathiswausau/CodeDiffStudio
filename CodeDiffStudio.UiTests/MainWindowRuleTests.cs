using System.IO;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using CodeDiffStudio.Rendering;
using ICSharpCode.AvalonEdit;
using ICSharpCode.AvalonEdit.Rendering;

namespace CodeDiffStudio.UiTests
{
    /// <summary>
    /// Contains tests for choosing comparison rules in the Options menu.
    /// </summary>
    [TestClass]
    public sealed class MainWindowRuleTests
    {
        /// <summary>
        /// The result shown when only ignored differences remain.
        /// </summary>
        private const string EqualUnderRules = "Text is equal under the active rules, but not identical.";

        /// <summary>
        /// The path of the file loaded in the left pane.
        /// </summary>
        private string leftPath = string.Empty;

        /// <summary>
        /// The path of the file loaded in the right pane.
        /// </summary>
        private string rightPath = string.Empty;

        /// <summary>
        /// The temporary folder that holds this test's files.
        /// </summary>
        private string testFolder = string.Empty;

        /// <summary>
        /// Creates the temporary folder and file paths.
        /// </summary>
        [TestInitialize]
        public void CreateTestFolder()
        {
            this.testFolder = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}");
            Directory.CreateDirectory(this.testFolder);

            this.leftPath = Path.Combine(this.testFolder, "left.txt");
            this.rightPath = Path.Combine(this.testFolder, "right.txt");
        }

        /// <summary>
        /// Removes the temporary files after each test.
        /// </summary>
        [TestCleanup]
        public void DeleteTestFolder()
        {
            Directory.Delete(this.testFolder, true);
        }

        /// <summary>
        /// Verifies that a new window compares exactly and says so.
        /// </summary>
        [STATestMethod]
        public void NewWindowUsesExactComparison()
        {
            MainWindow window = new MainWindow();

            try
            {
                AssertExact(window);
            }
            finally
            {
                window.Close();
            }
        }

        /// <summary>
        /// Verifies that each rule can be turned on and off alone, and that the result and the
        /// active rules follow it.
        /// </summary>
        /// <param name="menuItemName">The name of the rule's menu item.</param>
        /// <param name="leftText">The left file's text.</param>
        /// <param name="rightText">The right file's text.</param>
        /// <param name="activeRules">The text expected near the result.</param>
        [STATestMethod]
        [DataRow("IgnoreOuterWhitespaceMenuItem", "a\r\n", "  a\t\r\n", "Ignoring: leading and trailing whitespace")]
        [DataRow("IgnoreAllWhitespaceMenuItem", "a b\r\n", "ab\r\n", "Ignoring: all whitespace")]
        [DataRow("IgnoreCaseMenuItem", "É\r\n", "é\r\n", "Ignoring: case")]
        [DataRow("IgnoreLineEndingsMenuItem", "a\r\n", "a\n", "Ignoring: line endings")]
        [DataRow("IgnoreFinalLineEndingMenuItem", "a\r\n", "a", "Ignoring: missing final line ending")]
        public void EachRuleTurnsOnAndOff(
            string menuItemName,
            string leftText,
            string rightText,
            string activeRules)
        {
            this.RunWithFiles(leftText, rightText, async window =>
            {
                MenuItem ruleItem = (MenuItem)window.FindName(menuItemName);
                Assert.AreEqual("Files differ. Difference blocks: 1.", window.ComparisonStatus.Text);

                await ClickAsync(window, ruleItem);
                Assert.IsTrue(ruleItem.IsChecked);
                Assert.IsTrue(window.ExactComparisonMenuItem.IsEnabled);
                Assert.AreEqual(activeRules, window.ActiveRules.Text);
                Assert.AreEqual(EqualUnderRules, window.ComparisonStatus.Text);
                Assert.IsFalse(window.NextDifferenceButton.IsEnabled);

                // Whitespace is a choice, so another choice turns it off. The other rules turn off alone.
                bool isWhitespace = menuItemName.Contains("Whitespace");
                await ClickAsync(window, isWhitespace ? window.CompareAllWhitespaceMenuItem : ruleItem);
                AssertExact(window);
                Assert.AreEqual("Files differ. Difference blocks: 1.", window.ComparisonStatus.Text);
            });
        }

        /// <summary>
        /// Verifies that rules hide only formatting differences in files that also have a real
        /// change, that line numbers and text stay the original ones, and that Exact Comparison
        /// shows the ignored differences again.
        /// </summary>
        [STATestMethod]
        public void ExactComparisonRevealsIgnoredDifferences()
        {
            string leftText = "  Título 😀\r\nalpha\r\nsame\r\nprice 10\r\nend\r\n";
            string rightText = "Título 😀\nALPHA\r\nsame\r\nprice 20\r\nend";

            this.RunWithFiles(leftText, rightText, async window =>
            {
                byte[] leftBytes = File.ReadAllBytes(this.leftPath);
                byte[] rightBytes = File.ReadAllBytes(this.rightPath);

                Assert.AreEqual("Files differ. Difference blocks: 2.", window.ComparisonStatus.Text);
                CollectionAssert.AreEquivalent(new[] { 1, 2, 4, 5 }, GetMarkedLines(window.LeftFileContents));

                await ClickAsync(window, window.IgnoreOuterWhitespaceMenuItem);
                await ClickAsync(window, window.IgnoreCaseMenuItem);
                await ClickAsync(window, window.IgnoreLineEndingsMenuItem);
                await ClickAsync(window, window.IgnoreFinalLineEndingMenuItem);

                Assert.AreEqual(
                    "Ignoring: leading and trailing whitespace, case, line endings, missing final line ending",
                    window.ActiveRules.Text);
                Assert.AreEqual("Files differ. Difference blocks: 1.", window.ComparisonStatus.Text);
                CollectionAssert.AreEquivalent(new[] { 4 }, GetMarkedLines(window.LeftFileContents));
                CollectionAssert.AreEquivalent(new[] { 4 }, GetMarkedLines(window.RightFileContents));
                Assert.AreEqual(leftText, window.LeftFileContents.Text);
                Assert.AreEqual(rightText, window.RightFileContents.Text);

                await ClickAsync(window, window.ExactComparisonMenuItem);

                AssertExact(window);
                Assert.AreEqual("Files differ. Difference blocks: 2.", window.ComparisonStatus.Text);
                CollectionAssert.AreEquivalent(new[] { 1, 2, 4, 5 }, GetMarkedLines(window.LeftFileContents));
                CollectionAssert.AreEqual(leftBytes, File.ReadAllBytes(this.leftPath));
                CollectionAssert.AreEqual(rightBytes, File.ReadAllBytes(this.rightPath));
            });
        }

        /// <summary>
        /// Verifies that exactly one whitespace choice is on, and that changing it leaves the other
        /// rules as they were.
        /// </summary>
        [STATestMethod]
        public void ExactlyOneWhitespaceChoiceIsOn()
        {
            this.RunWithFiles(" a b\r\n", "A b \r\n", async window =>
            {
                await ClickAsync(window, window.IgnoreCaseMenuItem);
                AssertWhitespaceChoice(window, window.CompareAllWhitespaceMenuItem, "Ignoring: case");

                await ClickAsync(window, window.IgnoreOuterWhitespaceMenuItem);
                AssertWhitespaceChoice(
                    window,
                    window.IgnoreOuterWhitespaceMenuItem,
                    "Ignoring: leading and trailing whitespace, case");

                await ClickAsync(window, window.IgnoreAllWhitespaceMenuItem);
                AssertWhitespaceChoice(
                    window,
                    window.IgnoreAllWhitespaceMenuItem,
                    "Ignoring: all whitespace, case");

                await ClickAsync(window, window.CompareAllWhitespaceMenuItem);
                AssertWhitespaceChoice(window, window.CompareAllWhitespaceMenuItem, "Ignoring: case");
            });
        }

        /// <summary>
        /// Verifies that the whitespace choices use a dot and the other rules a check mark, and that
        /// each mark shows only while its item is on.
        /// </summary>
        [STATestMethod]
        public void MarksShowWhichItemsAreOn()
        {
            this.RunWithFiles("a\r\n", "b\r\n", async window =>
            {
                await ClickAsync(window, window.IgnoreCaseMenuItem);

                AssertMark(window.CompareAllWhitespaceMenuItem, "●", Visibility.Visible);
                AssertMark(window.IgnoreOuterWhitespaceMenuItem, "●", Visibility.Hidden);
                AssertMark(window.IgnoreAllWhitespaceMenuItem, "●", Visibility.Hidden);
                AssertMark(window.IgnoreCaseMenuItem, "✓", Visibility.Visible);
                AssertMark(window.IgnoreLineEndingsMenuItem, "✓", Visibility.Hidden);
                AssertMark(window.IgnoreFinalLineEndingMenuItem, "✓", Visibility.Hidden);
                AssertMark(window.SynchronizeScrollingMenuItem, "✓", Visibility.Visible);
            });
        }

        /// <summary>
        /// Verifies that choosing the current whitespace choice again changes nothing, and that the
        /// selected difference stays selected.
        /// </summary>
        [STATestMethod]
        public void ChoosingSameWhitespaceChoiceChangesNothing()
        {
            this.RunWithFiles("a\r\n", "b\r\n", async window =>
            {
                window.MoveToDifference(1);
                await ClickAsync(window, window.CompareAllWhitespaceMenuItem);
                AssertExact(window);
                Assert.AreEqual("Difference 1 of 1", window.DifferencePosition.Text);

                await ClickAsync(window, window.IgnoreAllWhitespaceMenuItem);
                await ClickAsync(window, window.IgnoreAllWhitespaceMenuItem);
                Assert.IsTrue(window.IgnoreAllWhitespaceMenuItem.IsChecked);
                Assert.AreEqual("Ignoring: all whitespace", window.ActiveRules.Text);
            });
        }

        /// <summary>
        /// Verifies that text with no differences at all is called identical even with a rule on.
        /// </summary>
        [STATestMethod]
        public void IdenticalTextIsCalledIdenticalWithRulesOn()
        {
            this.RunWithFiles("a\r\n", "a\r\n", async window =>
            {
                await ClickAsync(window, window.IgnoreCaseMenuItem);
                Assert.AreEqual("Text is identical.", window.ComparisonStatus.Text);
                Assert.AreEqual("Ignoring: case", window.ActiveRules.Text);
            });
        }

        /// <summary>
        /// Verifies that a rule chosen before any file is open applies to Open, Refresh and Swap.
        /// </summary>
        [STATestMethod]
        public void OpenRefreshAndSwapUseActiveRules()
        {
            File.WriteAllText(this.leftPath, "one\r\n");
            File.WriteAllText(this.rightPath, "ONE\r\n");

            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    await ClickAsync(window, window.IgnoreCaseMenuItem);
                    Assert.AreEqual("Ignoring: case", window.ActiveRules.Text);
                    Assert.AreEqual("Open two files to compare.", window.ComparisonStatus.Text);

                    await window.LoadFileAsync(PaneSelection.Left, this.leftPath);
                    await window.LoadFileAsync(PaneSelection.Right, this.rightPath);
                    Assert.AreEqual(EqualUnderRules, window.ComparisonStatus.Text);

                    await window.SwapFilesAsync();
                    Assert.AreEqual(EqualUnderRules, window.ComparisonStatus.Text);

                    File.WriteAllText(this.leftPath, "two\r\n");
                    File.WriteAllText(this.rightPath, "TWO\r\n");
                    await window.RefreshFilesAsync();
                    Assert.AreEqual(EqualUnderRules, window.ComparisonStatus.Text);
                    Assert.AreEqual("Ignoring: case", window.ActiveRules.Text);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Verifies that gaps are redrawn when a rule changes how lines match, although the text is
        /// not loaded again.
        /// </summary>
        [STATestMethod]
        public void ChangingRuleMovesGaps()
        {
            // Compared exactly, only one line matches. Ignoring case, all three left lines do.
            this.RunWithFiles("A\r\nb\r\nx\r\n", "x\r\na\r\nb\r\nX\r\n", async window =>
            {
                TextView leftView = window.LeftFileContents.TextArea.TextView;
                TextView rightView = window.RightFileContents.TextArea.TextView;
                double lineHeight = leftView.DefaultLineHeight;

                await ClickAsync(window, window.IgnoreCaseMenuItem);
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);

                Assert.AreEqual("Files differ. Difference blocks: 1.", window.ComparisonStatus.Text);
                Assert.AreEqual(GetTextTop(rightView, 2), GetTextTop(leftView, 1), 0.01);
                Assert.AreEqual(GetTextTop(rightView, 4), GetTextTop(leftView, 3), 0.01);
                Assert.AreEqual(rightView.DocumentHeight, leftView.DocumentHeight, 0.01);
                Assert.AreEqual(5 * lineHeight, leftView.DocumentHeight, 0.01);
            });
        }

        /// <summary>
        /// Verifies that Esc while a rule change is comparing keeps the previous result, rules and
        /// check marks together.
        /// </summary>
        [STATestMethod]
        public void EscapeDuringRuleChangeKeepsPreviousRules()
        {
            RuleComparer comparer = new RuleComparer();

            this.RunWithFiles("a\r\n", "A\r\n", comparer, async window =>
            {
                comparer.WaitForCancellation = true;
                Task change = ClickAsync(window, window.IgnoreCaseMenuItem);
                Assert.IsFalse(window.OptionsMenuItem.IsEnabled);

                window.RaiseEvent(
                    new KeyEventArgs(
                        Keyboard.PrimaryDevice,
                        PresentationSource.FromVisual(window),
                        0,
                        Key.Escape)
                    {
                        RoutedEvent = Keyboard.PreviewKeyDownEvent,
                    });
                await change;

                AssertExact(window);
                Assert.AreEqual(
                    "Rule change cancelled. Showing previous comparison. Files differ. Difference blocks: 1.",
                    window.ComparisonStatus.Text);

                comparer.WaitForCancellation = false;
                await ClickAsync(window, window.IgnoreCaseMenuItem);
                Assert.AreEqual(EqualUnderRules, window.ComparisonStatus.Text);
            });
        }

        /// <summary>
        /// Verifies that a rule change that goes over a limit keeps the previous result, rules and
        /// check marks together.
        /// </summary>
        [STATestMethod]
        public void FailedRuleChangeKeepsPreviousRules()
        {
            RuleComparer comparer = new RuleComparer();

            this.RunWithFiles("a\r\n", "A\r\n", comparer, async window =>
            {
                comparer.ReportLimit = true;
                await ClickAsync(window, window.IgnoreCaseMenuItem);

                AssertExact(window);
                string status = window.ComparisonStatus.Text;
                StringAssert.StartsWith(status, "Showing previous comparison. Files differ. Difference blocks: 1.");
                StringAssert.Contains(status, "Couldn't compare the files with the new rules:");
                StringAssert.Contains(status, this.leftPath);
                StringAssert.Contains(status, this.rightPath);
                Assert.IsTrue(window.NextDifferenceButton.IsEnabled);
            });
        }

        /// <summary>
        /// Verifies that every rule has a different access key, so the Options menu works from the
        /// keyboard, and that a screen reader gets its name and checked state.
        /// </summary>
        [STATestMethod]
        public void RuleItemsWorkWithKeyboardAndScreenReader()
        {
            MainWindow window = new MainWindow();

            try
            {
                MenuItem[] items = window.OptionsMenuItem.Items.OfType<MenuItem>().ToArray();
                MenuItem[] commands =
                [
                    window.ExactComparisonMenuItem,
                    window.SaveSettingsNowMenuItem,
                    window.SaveSettingsAsMenuItem,
                    window.LoadSettingsMenuItem,
                ];
                Assert.AreEqual(11, items.Length);

                char[] accessKeys = items
                    .Select(item => (string)item.Header)
                    .Select(header => char.ToUpperInvariant(header[header.IndexOf('_') + 1]))
                    .ToArray();
                CollectionAssert.AllItemsAreUnique(accessKeys);

                foreach (MenuItem item in items)
                {
                    AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(item);
                    Assert.AreEqual(((string)item.Header).Replace("_", string.Empty), peer.GetName());

                    // A command has no on or off state to read.
                    bool isCommand = commands.Contains(item);
                    Assert.AreEqual(isCommand, peer.GetPattern(PatternInterface.Toggle) is null);
                }
            }
            finally
            {
                window.Close();
            }
        }

        /// <summary>
        /// Checks that the window shows an exact comparison with every rule off.
        /// </summary>
        /// <param name="window">The window to check.</param>
        private static void AssertExact(MainWindow window)
        {
            Assert.AreEqual("Exact comparison", window.ActiveRules.Text);
            Assert.IsFalse(window.ExactComparisonMenuItem.IsEnabled);
            Assert.IsTrue(window.CompareAllWhitespaceMenuItem.IsChecked);
            Assert.IsFalse(window.IgnoreOuterWhitespaceMenuItem.IsChecked);
            Assert.IsFalse(window.IgnoreAllWhitespaceMenuItem.IsChecked);
            Assert.IsFalse(window.IgnoreCaseMenuItem.IsChecked);
            Assert.IsFalse(window.IgnoreLineEndingsMenuItem.IsChecked);
            Assert.IsFalse(window.IgnoreFinalLineEndingMenuItem.IsChecked);
        }

        /// <summary>
        /// Chooses a menu item as a user would, then waits for the comparison to finish.
        /// </summary>
        /// <param name="window">The window that owns the menu.</param>
        /// <param name="item">The menu item to choose.</param>
        /// <returns>A task that completes when the window is ready again.</returns>
        private static async Task ClickAsync(MainWindow window, MenuItem item)
        {
            if (item.IsCheckable)
            {
                item.IsChecked = !item.IsChecked;
            }

            item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

            while (!window.OptionsMenuItem.IsEnabled)
            {
                await Task.Delay(10);
            }
        }

        /// <summary>
        /// Checks the mark beside a menu item.
        /// </summary>
        /// <param name="item">The menu item.</param>
        /// <param name="text">The expected mark.</param>
        /// <param name="visibility">Whether the mark should show.</param>
        private static void AssertMark(MenuItem item, string text, Visibility visibility)
        {
            item.ApplyTemplate();
            TextBlock mark = (TextBlock)item.Template.FindName("Mark", item);
            Assert.AreEqual(text, mark.Text);
            Assert.AreEqual(visibility, mark.Visibility);
        }

        /// <summary>
        /// Checks that only the given whitespace choice is on, and the text above the result.
        /// </summary>
        /// <param name="window">The window to check.</param>
        /// <param name="choice">The choice that should be on.</param>
        /// <param name="activeRules">The text expected near the result.</param>
        private static void AssertWhitespaceChoice(MainWindow window, MenuItem choice, string activeRules)
        {
            MenuItem[] choices =
            {
                window.CompareAllWhitespaceMenuItem,
                window.IgnoreOuterWhitespaceMenuItem,
                window.IgnoreAllWhitespaceMenuItem,
            };

            Assert.AreSame(choice, choices.Single(item => item.IsChecked));
            Assert.AreEqual(activeRules, window.ActiveRules.Text);
        }

        /// <summary>
        /// Gets the line numbers that have a difference symbol.
        /// </summary>
        /// <param name="pane">The pane to read.</param>
        /// <returns>The marked line numbers.</returns>
        private static int[] GetMarkedLines(TextEditor pane)
        {
            return pane.TextArea.LeftMargins.OfType<DifferenceMarkerMargin>().Single().LineMarkers.Keys.ToArray();
        }

        /// <summary>
        /// Gets the vertical position of a line's text, measured from the top of the document.
        /// </summary>
        /// <param name="view">The editor view to read.</param>
        /// <param name="lineNumber">The line number.</param>
        /// <returns>The position of the top of the text.</returns>
        private static double GetTextTop(TextView view, int lineNumber)
        {
            VisualLine line = view.GetOrConstructVisualLine(view.Document.GetLineByNumber(lineNumber));
            return line.GetTextLineVisualYPosition(line.TextLines[0], VisualYPosition.TextTop);
        }

        /// <summary>
        /// Loads two files into a window that is shown off-screen, then runs a check on it.
        /// </summary>
        /// <param name="leftText">The left file's text.</param>
        /// <param name="rightText">The right file's text.</param>
        /// <param name="check">The check to run.</param>
        private void RunWithFiles(string leftText, string rightText, Func<MainWindow, Task> check)
        {
            this.RunWithFiles(leftText, rightText, new FileComparer(), check);
        }

        /// <summary>
        /// Loads two files into a window that uses the given comparer and is shown off-screen, then
        /// runs a check on it.
        /// </summary>
        /// <param name="leftText">The left file's text.</param>
        /// <param name="rightText">The right file's text.</param>
        /// <param name="comparer">The comparer for the window to use.</param>
        /// <param name="check">The check to run.</param>
        private void RunWithFiles(
            string leftText,
            string rightText,
            IFileComparer comparer,
            Func<MainWindow, Task> check)
        {
            File.WriteAllText(this.leftPath, leftText);
            File.WriteAllText(this.rightPath, rightText);

            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow(new TextFileReader(), comparer)
                {
                    WindowStartupLocation = WindowStartupLocation.Manual,
                    Left = -10_000,
                    Top = -10_000,
                    ShowActivated = false,
                    ShowInTaskbar = false,
                };

                try
                {
                    window.Show();
                    await window.LoadFileAsync(PaneSelection.Left, this.leftPath);
                    await window.LoadFileAsync(PaneSelection.Right, this.rightPath);
                    await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                    await check(window);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Compares files normally, but can wait for Esc or report a limit instead.
        /// </summary>
        private sealed class RuleComparer : IFileComparer
        {
            /// <summary>
            /// Does the actual comparing.
            /// </summary>
            private readonly FileComparer comparer = new FileComparer();

            /// <summary>
            /// Gets or sets a value indicating whether comparisons go over a limit.
            /// </summary>
            public bool ReportLimit { get; set; }

            /// <summary>
            /// Gets or sets a value indicating whether comparisons wait until they are cancelled.
            /// </summary>
            public bool WaitForCancellation { get; set; }

            /// <summary>
            /// Compares text exactly.
            /// </summary>
            /// <param name="originalText">The original file text.</param>
            /// <param name="newText">The new file text.</param>
            /// <param name="cancellationToken">The token used to request cancellation.</param>
            /// <returns>The completed comparison results.</returns>
            public ComparisonResults CompareText(
                string originalText,
                string newText,
                CancellationToken cancellationToken = default)
            {
                return this.CompareText(originalText, newText, ComparisonRules.Exact, cancellationToken);
            }

            /// <summary>
            /// Compares text under the given rules, unless the test asked to wait or fail.
            /// </summary>
            /// <param name="originalText">The original file text.</param>
            /// <param name="newText">The new file text.</param>
            /// <param name="rules">The differences to ignore.</param>
            /// <param name="cancellationToken">The token used to request cancellation.</param>
            /// <returns>The completed comparison results.</returns>
            public ComparisonResults CompareText(
                string originalText,
                string newText,
                ComparisonRules rules,
                CancellationToken cancellationToken = default)
            {
                if (this.ReportLimit)
                {
                    throw new ComparisonLimitExceededException();
                }

                if (this.WaitForCancellation)
                {
                    cancellationToken.WaitHandle.WaitOne(TimeSpan.FromSeconds(10));
                    cancellationToken.ThrowIfCancellationRequested();
                }

                return this.comparer.CompareText(originalText, newText, rules, cancellationToken);
            }
        }
    }
}
