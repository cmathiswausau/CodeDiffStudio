using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using CodeDiffStudio.Rendering;
using ICSharpCode.AvalonEdit;

namespace CodeDiffStudio.UiTests
{
    /// <summary>
    /// Contains tests for highlighting changed characters inside changed lines.
    /// </summary>
    [TestClass]
    public sealed class MainWindowHighlightTests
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
        /// Verifies that only the changed characters are highlighted, and only on the side that
        /// contains them.
        /// </summary>
        /// <param name="leftText">The left file's text.</param>
        /// <param name="rightText">The right file's text.</param>
        /// <param name="leftRanges">The expected left ranges, as line:start+length.</param>
        /// <param name="rightRanges">The expected right ranges, as line:start+length.</param>
        [STATestMethod]
        [DataRow("one\r\ntwo\r\n", "one\r\nTWO\r\n", "2:0+3", "2:0+3", DisplayName = "Changed word")]
        [DataRow("colour\r\n", "color\r\n", "1:4+1", "", DisplayName = "Character on one side")]
        [DataRow("same\r\n", "same\n", "1:4+1", "", DisplayName = "Line ending only")]
        [DataRow("one\r\n", "one\r\ntwo\r\n", "", "", DisplayName = "Added line")]
        public void ChangedCharactersAreHighlighted(
            string leftText,
            string rightText,
            string leftRanges,
            string rightRanges)
        {
            File.WriteAllText(this.leftPath, leftText);
            File.WriteAllText(this.rightPath, rightText);

            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    await window.LoadFileAsync(PaneSelection.Left, this.leftPath);
                    await window.LoadFileAsync(PaneSelection.Right, this.rightPath);

                    Assert.AreEqual(leftRanges, GetRanges(window.LeftFileContents));
                    Assert.AreEqual(rightRanges, GetRanges(window.RightFileContents));

                    await window.SwapFilesAsync();

                    Assert.AreEqual(rightRanges, GetRanges(window.LeftFileContents));
                    Assert.AreEqual(leftRanges, GetRanges(window.RightFileContents));
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Verifies that old highlights are removed when the files become identical.
        /// </summary>
        [STATestMethod]
        public void IdenticalFilesHaveNoHighlights()
        {
            File.WriteAllText(this.leftPath, "one\r\ntwo\r\n");
            File.WriteAllText(this.rightPath, "one\r\nTWO\r\n");

            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    await window.LoadFileAsync(PaneSelection.Left, this.leftPath);
                    await window.LoadFileAsync(PaneSelection.Right, this.rightPath);
                    Assert.AreNotEqual(string.Empty, GetRanges(window.LeftFileContents));

                    await window.LoadFileAsync(PaneSelection.Right, this.leftPath);

                    Assert.AreEqual("Files are identical.", window.ComparisonStatus.Text);
                    Assert.AreEqual(string.Empty, GetRanges(window.LeftFileContents));
                    Assert.AreEqual(string.Empty, GetRanges(window.RightFileContents));
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Verifies that a changed character is drawn in the highlight color even when only part
        /// of it differs, as with two similar emoji.
        /// </summary>
        /// <param name="leftText">The left file's text.</param>
        /// <param name="rightText">The right file's text.</param>
        [STATestMethod]
        [DataRow("two", "TWO", DisplayName = "Letters")]
        [DataRow("a 😀", "a 😁", DisplayName = "Emoji")]
        [DataRow("👍🏽 b", "👍🏿 b", DisplayName = "Emoji skin tone")]
        [DataRow("cafe\u0301", "cafe\u0300", DisplayName = "Combining accent")]
        [DataRow("same\r\nend", "same\nend", DisplayName = "Line ending")]
        public void ChangedCharactersAreDrawn(string leftText, string rightText)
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
                    await window.LoadFileAsync(PaneSelection.Right, this.leftPath);
                    await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                    Assert.IsFalse(ShowsHighlightColor(window.LeftFileContents));

                    await window.LoadFileAsync(PaneSelection.Right, this.rightPath);
                    await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                    Assert.IsTrue(ShowsHighlightColor(window.LeftFileContents));
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Gets a pane's highlighted character ranges as text, such as "2:0+3" for the first three
        /// characters of line 2.
        /// </summary>
        /// <param name="pane">The pane to read.</param>
        /// <returns>The ranges separated by spaces, or an empty string when there are none.</returns>
        private static string GetRanges(TextEditor pane)
        {
            LineDifferenceBackgroundRenderer renderer = pane.TextArea.TextView.BackgroundRenderers
                .OfType<LineDifferenceBackgroundRenderer>()
                .Single();

            return string.Join(
                " ",
                renderer.CharacterRanges.SelectMany(line => line.Value.Select(
                    range => $"{line.Key}:{range.StartOffset}+{range.Length}")));
        }

        /// <summary>
        /// Draws a pane to a picture and looks for the changed-character color.
        /// </summary>
        /// <param name="pane">The pane to draw.</param>
        /// <returns><see langword="true" /> when the color appears; otherwise, <see langword="false" />.</returns>
        private static bool ShowsHighlightColor(TextEditor pane)
        {
            RenderTargetBitmap picture = new RenderTargetBitmap(
                (int)pane.ActualWidth,
                (int)pane.ActualHeight,
                96,
                96,
                PixelFormats.Pbgra32);
            picture.Render(pane.TextArea.TextView);

            // Each pixel is stored as four bytes: blue, green, red and opacity.
            byte[] pixels = new byte[picture.PixelWidth * picture.PixelHeight * 4];
            picture.CopyPixels(pixels, picture.PixelWidth * 4, 0);
            Color highlight = ((SolidColorBrush)DifferenceBrushes.ChangedCharacters).Color;

            return pixels.Chunk(4).Any(pixel =>
                pixel[0] == highlight.B &&
                pixel[1] == highlight.G &&
                pixel[2] == highlight.R);
        }
    }
}
