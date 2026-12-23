using System.IO;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using CodeDiffStudio.Rendering;
using ICSharpCode.AvalonEdit;
using ICSharpCode.AvalonEdit.Rendering;

namespace CodeDiffStudio.UiTests
{
    /// <summary>
    /// Contains tests for the gaps that keep matching lines level in both panes.
    /// </summary>
    [TestClass]
    public sealed class MainWindowGapTests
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
        /// Verifies that a matching line is level in both panes, that both panes are equally tall,
        /// and that the gaps never become part of the text.
        /// </summary>
        /// <param name="leftText">The left file's text.</param>
        /// <param name="rightText">The right file's text.</param>
        /// <param name="leftLine">The left line number to check.</param>
        /// <param name="rightLine">The matching right line number.</param>
        [STATestMethod]
        [DataRow("b\r\n", "a\r\nb\r\n", 1, 2, DisplayName = "Gap at the start")]
        [DataRow("a\r\nb\r\n", "a\r\nx\r\ny\r\nb\r\n", 2, 4, DisplayName = "Gap in the middle")]
        [DataRow("a\r\nb\r\n", "a\r\nb\r\nx\r\n", 3, 4, DisplayName = "Gap before the last empty line")]
        [DataRow("a\r\nb", "a\r\nb\r\nx", 1, 1, DisplayName = "Gap after the last line")]
        [DataRow("", "a\r\nb\r\n", 1, 3, DisplayName = "Empty file")]
        [DataRow("a\r\na\r\nb\r\n", "a\r\na\r\na\r\nb\r\n", 3, 4, DisplayName = "Repeated lines")]
        public void MatchingLinesStayLevel(string leftText, string rightText, int leftLine, int rightLine)
        {
            this.RunWithFiles(leftText, rightText, async window =>
            {
                AssertLevel(window, leftLine, rightLine);
                Assert.AreEqual(leftText, window.LeftFileContents.Text);
                Assert.AreEqual(rightText, window.RightFileContents.Text);

                window.LeftFileContents.SelectAll();
                Assert.AreEqual(leftText, window.LeftFileContents.SelectedText);

                await window.SwapFilesAsync();
                AssertLevel(window, rightLine, leftLine);
            });
        }

        /// <summary>
        /// Verifies that gaps outside the visible part of a long file still count toward its
        /// height, and that they are removed when the files become identical.
        /// </summary>
        [STATestMethod]
        public void OffScreenGapsAreMeasuredAndRemoved()
        {
            string[] lines = Enumerable.Range(1, 300).Select(number => $"line {number}\r\n").ToArray();
            string rightText = string.Concat(lines);
            string leftText = string.Concat(lines.Where((_, index) => index % 50 != 40));

            this.RunWithFiles(leftText, rightText, async window =>
            {
                TextView leftView = window.LeftFileContents.TextArea.TextView;
                double heightWithGaps = leftView.DocumentHeight;
                AssertLevel(window, 295, 301);

                await window.LoadFileAsync(PaneSelection.Right, this.leftPath);
                AssertLevel(window, 295, 295);
                Assert.AreEqual(heightWithGaps - (6 * leftView.DefaultLineHeight), leftView.DocumentHeight, 0.01);
            });
        }

        /// <summary>
        /// Verifies that the arrow keys move past an empty line with a gap in single steps.
        /// </summary>
        [STATestMethod]
        public void CaretMovesPastGapInSingleSteps()
        {
            this.RunWithFiles("a\r\n\r\nb\r\n", "a\r\nx\r\n\r\nb\r\n", async window =>
            {
                TextEditor pane = window.LeftFileContents;
                pane.CaretOffset = 1;
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);

                EditingCommands.MoveRightByCharacter.Execute(null, pane.TextArea);
                Assert.AreEqual(2, pane.TextArea.Caret.Line);

                EditingCommands.MoveRightByCharacter.Execute(null, pane.TextArea);
                Assert.AreEqual(3, pane.TextArea.Caret.Line);

                EditingCommands.MoveLeftByCharacter.Execute(null, pane.TextArea);
                EditingCommands.MoveLeftByCharacter.Execute(null, pane.TextArea);
                Assert.AreEqual(1, pane.TextArea.Caret.Line);
            });
        }

        /// <summary>
        /// Verifies that the stripes beside a gap show the kind of difference in the other file.
        /// </summary>
        [STATestMethod]
        public void StripesBesideGapsMatchDifference()
        {
            this.RunWithFiles("a\r\nremoved\r\nb\r\n", "a\r\nb\r\n", async window =>
            {
                Assert.IsFalse(ShowsStripes(window.LeftFileContents, DifferenceBrushes.AddedGapStripes));
                Assert.IsTrue(ShowsStripes(window.RightFileContents, DifferenceBrushes.RemovedGapStripes));

                await window.SwapFilesAsync();
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);

                Assert.IsTrue(ShowsStripes(window.LeftFileContents, DifferenceBrushes.AddedGapStripes));
                Assert.IsFalse(ShowsStripes(window.RightFileContents, DifferenceBrushes.RemovedGapStripes));
            });
        }

        /// <summary>
        /// Draws a pane to a picture and looks for a stripe color.
        /// </summary>
        /// <param name="pane">The pane to draw.</param>
        /// <param name="stripes">The stripes to look for.</param>
        /// <returns><see langword="true" /> when the color appears; otherwise, <see langword="false" />.</returns>
        private static bool ShowsStripes(TextEditor pane, Brush stripes)
        {
            RenderTargetBitmap picture = new RenderTargetBitmap(
                (int)pane.ActualWidth,
                (int)pane.ActualHeight,
                96,
                96,
                PixelFormats.Pbgra32);
            picture.Render(pane.TextArea);

            // Each pixel is stored as four bytes: blue, green, red and opacity.
            byte[] pixels = new byte[picture.PixelWidth * picture.PixelHeight * 4];
            picture.CopyPixels(pixels, picture.PixelWidth * 4, 0);
            Color stripe = ((LinearGradientBrush)stripes).GradientStops.Last().Color;

            return pixels.Chunk(4).Any(pixel =>
                pixel[0] == stripe.B &&
                pixel[1] == stripe.G &&
                pixel[2] == stripe.R);
        }

        /// <summary>
        /// Checks that two matching lines have the same height on screen and that both panes are
        /// equally tall.
        /// </summary>
        /// <param name="window">The window to check.</param>
        /// <param name="leftLine">The left line number.</param>
        /// <param name="rightLine">The matching right line number.</param>
        private static void AssertLevel(MainWindow window, int leftLine, int rightLine)
        {
            Assert.AreEqual(
                GetTextTop(window.LeftFileContents, leftLine),
                GetTextTop(window.RightFileContents, rightLine),
                0.01);

            Assert.AreEqual(
                window.LeftFileContents.TextArea.TextView.DocumentHeight,
                window.RightFileContents.TextArea.TextView.DocumentHeight,
                0.01);
        }

        /// <summary>
        /// Gets the vertical position of a line's text, measured from the top of the document.
        /// </summary>
        /// <param name="pane">The pane to read.</param>
        /// <param name="lineNumber">The line number.</param>
        /// <returns>The position of the top of the text.</returns>
        private static double GetTextTop(TextEditor pane, int lineNumber)
        {
            VisualLine line = pane.TextArea.TextView.GetOrConstructVisualLine(
                pane.Document.GetLineByNumber(lineNumber));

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
            File.WriteAllText(this.leftPath, leftText);
            File.WriteAllText(this.rightPath, rightText);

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
    }
}
