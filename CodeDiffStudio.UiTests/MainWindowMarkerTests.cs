using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using CodeDiffStudio.Rendering;
using ICSharpCode.AvalonEdit;

namespace CodeDiffStudio.UiTests
{
    /// <summary>
    /// Contains tests for the difference symbols beside the lines and the legend that explains them.
    /// </summary>
    [TestClass]
    public sealed class MainWindowMarkerTests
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
        /// Creates two files with a changed line, a removed line and an added line.
        /// </summary>
        [TestInitialize]
        public void CreateTestFiles()
        {
            this.testFolder = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}");
            Directory.CreateDirectory(this.testFolder);

            this.leftPath = Path.Combine(this.testFolder, "left.txt");
            this.rightPath = Path.Combine(this.testFolder, "right.txt");

            File.WriteAllText(this.leftPath, "two\r\nsame\r\nremoved\r\nmiddle\r\n");
            File.WriteAllText(this.rightPath, "TWO\r\nsame\r\nmiddle\r\nadded\r\n");
        }

        /// <summary>
        /// Removes the temporary files after each test.
        /// </summary>
        [TestCleanup]
        public void DeleteTestFiles()
        {
            Directory.Delete(this.testFolder, true);
        }

        /// <summary>
        /// Verifies that each kind of difference has its own symbol, and that Swap updates them.
        /// </summary>
        [STATestMethod]
        public void ChangedLinesHaveSymbols()
        {
            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    await window.LoadFileAsync(PaneSelection.Left, this.leftPath);
                    await window.LoadFileAsync(PaneSelection.Right, this.rightPath);

                    Assert.AreEqual("1~ 3−", GetMarkers(window.LeftFileContents));
                    Assert.AreEqual("1~ 4+", GetMarkers(window.RightFileContents));

                    await window.SwapFilesAsync();

                    Assert.AreEqual("1~ 4−", GetMarkers(window.LeftFileContents));
                    Assert.AreEqual("1~ 3+", GetMarkers(window.RightFileContents));
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Verifies that a line has the line-ending symbol only when nothing else in it differs.
        /// </summary>
        /// <param name="leftText">The left file's text.</param>
        /// <param name="rightText">The right file's text.</param>
        /// <param name="ignoreWhitespace">Whether to ignore all whitespace.</param>
        /// <param name="expected">The expected symbols in both panes.</param>
        [STATestMethod]
        [DataRow("same\r\n", "same\n", false, "1↵", DisplayName = "Different style")]
        [DataRow("same\r\n", "same", false, "1↵", DisplayName = "Missing at the end")]
        [DataRow("\r\nend", "\nend", false, "1↵", DisplayName = "Blank line")]
        [DataRow("same \r\n", "same\r\n", false, "1~", DisplayName = "Trailing space")]
        [DataRow("same \r\n", "same\n", false, "1~", DisplayName = "Trailing space and ending")]
        [DataRow("one\r\n", "two\n", false, "1~", DisplayName = "Text and ending")]
        [DataRow("same \r\n", "same", true, "1↵", DisplayName = "Ignored space and ending")]
        public void LineEndingDifferencesHaveTheirOwnSymbol(
            string leftText,
            string rightText,
            bool ignoreWhitespace,
            string expected)
        {
            File.WriteAllText(this.leftPath, leftText);
            File.WriteAllText(this.rightPath, rightText);

            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    if (ignoreWhitespace)
                    {
                        window.IgnoreAllWhitespaceMenuItem.IsChecked = true;
                        window.IgnoreAllWhitespaceMenuItem.RaiseEvent(
                            new RoutedEventArgs(MenuItem.ClickEvent));
                    }

                    await window.LoadFileAsync(PaneSelection.Left, this.leftPath);
                    await window.LoadFileAsync(PaneSelection.Right, this.rightPath);

                    Assert.AreEqual(expected, GetMarkers(window.LeftFileContents));
                    Assert.AreEqual(expected, GetMarkers(window.RightFileContents));

                    await window.SwapFilesAsync();

                    Assert.AreEqual(expected, GetMarkers(window.LeftFileContents));
                    Assert.AreEqual(expected, GetMarkers(window.RightFileContents));
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Verifies that the symbols are drawn beside the lines, and are gone once the files are
        /// identical.
        /// </summary>
        [STATestMethod]
        public void SymbolsAreDrawnOnlyForDifferences()
        {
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
                    Assert.IsTrue(ShowsSymbols(window.LeftFileContents));
                    Assert.IsTrue(ShowsSymbols(window.RightFileContents));

                    await window.LoadFileAsync(PaneSelection.Right, this.leftPath);
                    await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                    Assert.AreEqual(string.Empty, GetMarkers(window.LeftFileContents));
                    Assert.IsFalse(ShowsSymbols(window.LeftFileContents));
                    Assert.IsFalse(ShowsSymbols(window.RightFileContents));
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Verifies that the legend explains every symbol and color.
        /// </summary>
        [STATestMethod]
        public void LegendExplainsSymbolsAndColors()
        {
            MainWindow window = new MainWindow();

            try
            {
                TextBlock[] items = window.DifferenceLegend.Children.OfType<TextBlock>().ToArray();

                Assert.AreEqual(6, items.Length);
                AssertLegendItem(items[0], $"{DifferenceMarkerMargin.Added} Added", DifferenceBrushes.Added);
                AssertLegendItem(items[1], $"{DifferenceMarkerMargin.Removed} Removed", DifferenceBrushes.Removed);
                AssertLegendItem(items[2], $"{DifferenceMarkerMargin.Modified} Changed", DifferenceBrushes.Modified);
                AssertLegendItem(items[3], "Changed text", DifferenceBrushes.ChangedCharacters);
                AssertLegendItem(
                    items[4],
                    $"{DifferenceMarkerMargin.LineEnding} Line ending",
                    DifferenceBrushes.ChangedCharacters);
                AssertLegendItem(items[5], "Selected", DifferenceBrushes.Selected);
            }
            finally
            {
                window.Close();
            }
        }

        /// <summary>
        /// Checks one legend entry's text and color.
        /// </summary>
        /// <param name="item">The legend entry.</param>
        /// <param name="text">The expected text.</param>
        /// <param name="background">The expected background.</param>
        private static void AssertLegendItem(TextBlock item, string text, Brush background)
        {
            Assert.AreEqual(text, item.Text);
            Assert.AreSame(background, item.Background);
        }

        /// <summary>
        /// Gets the column that shows a pane's difference symbols.
        /// </summary>
        /// <param name="pane">The pane to read.</param>
        /// <returns>The pane's symbol column.</returns>
        private static DifferenceMarkerMargin GetMargin(TextEditor pane)
        {
            return pane.TextArea.LeftMargins.OfType<DifferenceMarkerMargin>().Single();
        }

        /// <summary>
        /// Gets a pane's symbols as text, such as "3+" for a plus sign beside line 3.
        /// </summary>
        /// <param name="pane">The pane to read.</param>
        /// <returns>The symbols in line order, separated by spaces.</returns>
        private static string GetMarkers(TextEditor pane)
        {
            return string.Join(
                " ",
                GetMargin(pane).LineMarkers
                    .OrderBy(line => line.Key)
                    .Select(line => $"{line.Key}{line.Value}"));
        }

        /// <summary>
        /// Draws a pane's symbol column to a picture and checks whether anything appears in it.
        /// </summary>
        /// <param name="pane">The pane to draw.</param>
        /// <returns><see langword="true" /> when a symbol appears; otherwise, <see langword="false" />.</returns>
        private static bool ShowsSymbols(TextEditor pane)
        {
            DifferenceMarkerMargin margin = GetMargin(pane);

            // The picture includes the space to the column's left, so make it wide enough for both.
            RenderTargetBitmap picture = new RenderTargetBitmap(
                (int)pane.ActualWidth,
                (int)pane.ActualHeight,
                96,
                96,
                PixelFormats.Pbgra32);
            picture.Render(margin);

            // Every byte of an empty picture is zero.
            byte[] pixels = new byte[picture.PixelWidth * picture.PixelHeight * 4];
            picture.CopyPixels(pixels, picture.PixelWidth * 4, 0);
            return pixels.Any(value => value != 0);
        }
    }
}
