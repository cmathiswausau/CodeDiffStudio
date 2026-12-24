using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using ICSharpCode.AvalonEdit;
using ICSharpCode.AvalonEdit.Rendering;

namespace CodeDiffStudio.UiTests
{
    /// <summary>
    /// Contains tests for scrolling both panes together.
    /// </summary>
    [TestClass]
    public sealed class MainWindowScrollTests
    {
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
        /// Verifies that scrolling either pane moves the other one, including at both ends.
        /// </summary>
        /// <param name="change">The kind of difference between the files.</param>
        [STATestMethod]
        [DataRow("none", DisplayName = "Identical files")]
        [DataRow("gaps", DisplayName = "Added and removed lines")]
        [DataRow("longer", DisplayName = "Much longer right file")]
        [DataRow("wide", DisplayName = "Long line in one pane")]
        [DataRow("newline", DisplayName = "Final newline in one file")]
        public void ScrollingEitherPaneMovesTheOther(string change)
        {
            List<string> left = Enumerable.Range(1, 200).Select(number => $"line {number}").ToList();
            List<string> right = new List<string>(left);
            string rightEnding = "\r\n";

            switch (change)
            {
                case "gaps":
                    left.RemoveRange(20, 5);
                    right.RemoveRange(100, 8);
                    break;
                case "longer":
                    right.AddRange(Enumerable.Range(1, 300).Select(number => $"extra {number}"));
                    break;
                case "wide":
                    right[^1] += new string('x', 500);
                    break;
                case "newline":
                    rightEnding = string.Empty;
                    break;
            }

            string leftText = string.Join("\r\n", left) + "\r\n";
            string rightText = string.Join("\r\n", right) + rightEnding;

            this.RunWithFiles(leftText, rightText, async window =>
            {
                TextEditor[] panes = { window.LeftFileContents, window.RightFileContents };

                foreach (TextEditor pane in panes)
                {
                    foreach (double offset in new double[] { 900, 0, 1_000_000, 333 })
                    {
                        pane.ScrollToVerticalOffset(offset);
                        await WaitForLayout();

                        double furthestOffset = pane.ExtentHeight - pane.ViewportHeight;
                        Assert.AreEqual(Math.Min(offset, furthestOffset), pane.VerticalOffset, 0.01);
                        Assert.AreEqual(panes[0].VerticalOffset, panes[1].VerticalOffset, 0.01);
                    }
                }
            });
        }

        /// <summary>
        /// Verifies that the panes scroll sideways together, and that a pane whose lines are
        /// shorter waits at its end without pulling the other pane back.
        /// </summary>
        [STATestMethod]
        public void SidewaysScrollingMovesBothPanes()
        {
            string end = "\r\n" + string.Concat(Enumerable.Repeat("line\r\n", 200));
            string leftText = new string('x', 200) + "\r\n" + new string('y', 150) + end;
            string rightText = new string('x', 400) + "\r\n" + new string('y', 150) + end;

            this.RunWithFiles(leftText, rightText, async window =>
            {
                TextEditor left = window.LeftFileContents;
                TextEditor right = window.RightFileContents;

                MainWindow.ScrollSideways(left, 120);
                await WaitForLayout();
                Assert.AreEqual(120, left.HorizontalOffset, 0.01);
                Assert.AreEqual(120, right.HorizontalOffset, 0.01);

                MainWindow.ScrollSideways(right, -50);
                await WaitForLayout();
                Assert.AreEqual(70, left.HorizontalOffset, 0.01);
                Assert.AreEqual(70, right.HorizontalOffset, 0.01);

                right.ScrollToHorizontalOffset(2_000);
                await WaitForLayout();
                Assert.AreEqual(left.ExtentWidth - left.ViewportWidth, left.HorizontalOffset, 0.01);
                Assert.AreEqual(2_000, right.HorizontalOffset, 0.01);

                // The first left line is only partly visible, then hidden, so the left pane's
                // furthest point moves back. The right pane must stay where it is.
                left.ScrollToVerticalOffset(5);
                await WaitForLayout();
                Assert.AreEqual(5, right.VerticalOffset, 0.01);
                Assert.AreEqual(2_000, right.HorizontalOffset, 0.01);

                MainWindow.ScrollSideways(left, -100);
                await WaitForLayout();
                Assert.AreEqual(left.HorizontalOffset, right.HorizontalOffset, 0.01);

                left.ScrollToEnd();
                await WaitForLayout();
                Assert.AreEqual(0, left.HorizontalOffset);
                Assert.AreEqual(0, right.HorizontalOffset);
            });
        }

        /// <summary>
        /// Verifies that one scroll moves each pane once, so the panes don't keep moving each other.
        /// </summary>
        [STATestMethod]
        public void OneScrollMovesEachPaneOnce()
        {
            string text = string.Concat(Enumerable.Repeat("line\r\n", 200));

            this.RunWithFiles(text, text, async window =>
            {
                int moves = 0;
                window.LeftFileContents.TextArea.TextView.ScrollOffsetChanged += (_, _) => moves++;
                window.RightFileContents.TextArea.TextView.ScrollOffsetChanged += (_, _) => moves++;

                window.LeftFileContents.ScrollToVerticalOffset(500);
                await WaitForLayout();

                Assert.AreEqual(2, moves);
            });
        }

        /// <summary>
        /// Verifies that the menu item turns synchronized scrolling off and on, and that turning it
        /// on lines the panes up without losing the files.
        /// </summary>
        [STATestMethod]
        public void MenuItemTurnsSynchronizedScrollingOffAndOn()
        {
            string text = string.Concat(Enumerable.Repeat("line\r\n", 200));

            this.RunWithFiles(text, text, async window =>
            {
                MenuItem menuItem = window.SynchronizeScrollingMenuItem;
                Assert.IsTrue(menuItem.IsChecked);

                menuItem.IsChecked = false;
                menuItem.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                window.RightFileContents.ScrollToVerticalOffset(700);
                await WaitForLayout();
                Assert.AreEqual(0, window.LeftFileContents.VerticalOffset);

                menuItem.IsChecked = true;
                menuItem.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                await WaitForLayout();
                Assert.AreEqual(700, window.LeftFileContents.VerticalOffset, 0.01);
                Assert.AreEqual(700, window.RightFileContents.VerticalOffset, 0.01);
                Assert.AreEqual(text, window.LeftFileContents.Text);
                Assert.AreEqual(text, window.RightFileContents.Text);
            });
        }

        /// <summary>
        /// Verifies that moving between differences shows each one and keeps the panes together.
        /// </summary>
        [STATestMethod]
        public void NavigationKeepsPanesTogether()
        {
            List<string> left = Enumerable.Range(1, 300).Select(number => $"line {number}").ToList();
            List<string> right = new List<string>(left);
            right.InsertRange(250, Enumerable.Repeat("added", 60));
            left.InsertRange(150, Enumerable.Repeat("removed", 60));
            right[80] = "changed";

            this.RunWithFiles(string.Join("\r\n", left), string.Join("\r\n", right), async window =>
            {
                (TextEditor Pane, int Line)[] expected =
                {
                    (window.LeftFileContents, 81),
                    (window.LeftFileContents, 151),
                    (window.RightFileContents, 251),
                    (window.LeftFileContents, 81),
                };

                foreach ((TextEditor pane, int line) in expected)
                {
                    window.MoveToDifference(1);
                    await WaitForLayout();

                    TextView view = pane.TextArea.TextView;
                    double top = view.GetVisualTopByDocumentLine(line) - view.VerticalOffset;
                    Assert.IsTrue(top >= 0 && top < view.ActualHeight, $"Line {line} is at {top}.");
                    Assert.AreEqual(
                        window.LeftFileContents.VerticalOffset,
                        window.RightFileContents.VerticalOffset,
                        0.01);
                }
            });
        }

        /// <summary>
        /// Verifies that one file can be scrolled while the other pane is still empty, and that the
        /// second file opens at the same position.
        /// </summary>
        [STATestMethod]
        public void SingleFileScrollsBesideEmptyPane()
        {
            string text = string.Concat(Enumerable.Repeat("line\r\n", 200));

            this.RunWithFiles(text, null, async window =>
            {
                window.LeftFileContents.ScrollToVerticalOffset(500);
                await WaitForLayout();
                Assert.AreEqual(500, window.LeftFileContents.VerticalOffset, 0.01);
                Assert.AreEqual(0, window.RightFileContents.VerticalOffset);

                await window.LoadFileAsync(PaneSelection.Right, this.leftPath);
                await WaitForLayout();
                Assert.AreEqual(500, window.LeftFileContents.VerticalOffset, 0.01);
                Assert.AreEqual(500, window.RightFileContents.VerticalOffset, 0.01);
            });
        }

        /// <summary>
        /// Waits until the window has finished scrolling and drawing.
        /// </summary>
        /// <returns>A task that completes when the window is idle.</returns>
        private static async Task WaitForLayout()
        {
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        }

        /// <summary>
        /// Loads one or two files into a window that is shown off-screen, then runs a check on it.
        /// </summary>
        /// <param name="leftText">The left file's text.</param>
        /// <param name="rightText">The right file's text, or <see langword="null" /> to load only the left file.</param>
        /// <param name="check">The check to run.</param>
        private void RunWithFiles(string leftText, string? rightText, Func<MainWindow, Task> check)
        {
            File.WriteAllText(this.leftPath, leftText);

            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow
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
                    if (rightText is not null)
                    {
                        File.WriteAllText(this.rightPath, rightText);
                        await window.LoadFileAsync(PaneSelection.Right, this.rightPath);
                    }

                    await WaitForLayout();
                    await check(window);
                }
                finally
                {
                    window.Close();
                }
            });
        }
    }
}