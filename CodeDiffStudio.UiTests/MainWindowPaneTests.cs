using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using ICSharpCode.AvalonEdit.Editing;

namespace CodeDiffStudio.UiTests
{
    /// <summary>
    /// Contains tests for the side-by-side panes: focus, the active-pane indicator, read-only
    /// behavior and how representative files are displayed.
    /// </summary>
    [TestClass]
    public sealed class MainWindowPaneTests
    {
        /// <summary>
        /// The path of the first test file.
        /// </summary>
        private string alphaPath = string.Empty;

        /// <summary>
        /// The path of the second test file.
        /// </summary>
        private string betaPath = string.Empty;

        /// <summary>
        /// The temporary folder that holds this test's files.
        /// </summary>
        private string testFolder = string.Empty;

        /// <summary>
        /// Creates two small files that differ in two places.
        /// </summary>
        [TestInitialize]
        public void CreateTestFiles()
        {
            this.testFolder = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}");
            Directory.CreateDirectory(this.testFolder);

            this.alphaPath = Path.Combine(this.testFolder, "alpha.txt");
            this.betaPath = Path.Combine(this.testFolder, "beta.txt");

            File.WriteAllText(this.alphaPath, "one\r\ntwo\r\nthree\r\n");
            File.WriteAllText(this.betaPath, "one\r\nTWO\r\nthree\r\nfour\r\n");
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
        /// Verifies that the focused pane is marked by its border, its underlined label and the
        /// keyboard hint, and that the marks clear when focus leaves the panes.
        /// </summary>
        [STATestMethod]
        public void FocusedPaneIsMarkedActive()
        {
            MainWindow window = ShowOffScreen();

            try
            {
                Assert.AreEqual(Visibility.Collapsed, window.PaneKeyboardHint.Visibility);

                Keyboard.Focus(window.LeftFileContents.TextArea);

                Assert.IsTrue(IsUnderlined(window.LeftFileName));
                Assert.AreEqual(2.0, window.LeftFileContents.BorderThickness.Left);
                Assert.IsFalse(IsUnderlined(window.RightFileName));
                Assert.AreEqual(1.0, window.RightFileContents.BorderThickness.Left);
                Assert.AreEqual(Visibility.Visible, window.PaneKeyboardHint.Visibility);

                Keyboard.Focus(window.RightFileContents.TextArea);

                Assert.IsFalse(IsUnderlined(window.LeftFileName));
                Assert.IsTrue(IsUnderlined(window.RightFileName));
                Assert.AreEqual(Visibility.Visible, window.PaneKeyboardHint.Visibility);

                Keyboard.Focus(window.OpenLeftButton);

                Assert.IsFalse(IsUnderlined(window.RightFileName));
                Assert.AreEqual(Visibility.Collapsed, window.PaneKeyboardHint.Visibility);
            }
            finally
            {
                window.Close();
            }
        }

        /// <summary>
        /// Verifies that keyboard navigation moves out of each pane in both directions. Ctrl+Tab
        /// and Ctrl+Shift+Tab use this navigation; real key presses are checked by hand.
        /// </summary>
        [STATestMethod]
        public void KeyboardNavigationLeavesEachPane()
        {
            MainWindow window = ShowOffScreen();

            try
            {
                TextArea leftArea = window.LeftFileContents.TextArea;
                TextArea rightArea = window.RightFileContents.TextArea;

                Keyboard.Focus(leftArea);
                leftArea.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
                Assert.IsTrue(rightArea.IsKeyboardFocused);

                rightArea.MoveFocus(new TraversalRequest(FocusNavigationDirection.Previous));
                Assert.IsTrue(leftArea.IsKeyboardFocused);

                leftArea.MoveFocus(new TraversalRequest(FocusNavigationDirection.Previous));
                Assert.IsFalse(window.LeftFileContents.IsKeyboardFocusWithin);

                Keyboard.Focus(rightArea);
                rightArea.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
                Assert.IsFalse(window.RightFileContents.IsKeyboardFocusWithin);
            }
            finally
            {
                window.Close();
            }
        }

        /// <summary>
        /// Verifies that keyboard navigation in both directions reaches both panes but never the
        /// menu bar, which stays reachable by focusing it directly as Alt and F10 do.
        /// </summary>
        [STATestMethod]
        public void KeyboardNavigationSkipsMenuBar()
        {
            MainWindow window = ShowOffScreen();

            try
            {
                foreach (FocusNavigationDirection direction in new[] { FocusNavigationDirection.Next, FocusNavigationDirection.Previous })
                {
                    Keyboard.Focus(window.OpenLeftButton);
                    bool reachedLeftPane = false;
                    bool reachedRightPane = false;

                    for (int step = 0; step < 20; step++)
                    {
                        UIElement focused = (UIElement)Keyboard.FocusedElement;
                        focused.MoveFocus(new TraversalRequest(direction));

                        Assert.IsFalse(window.MainMenu.IsKeyboardFocusWithin, $"{direction} navigation entered the menu bar.");
                        reachedLeftPane |= window.LeftFileContents.IsKeyboardFocusWithin;
                        reachedRightPane |= window.RightFileContents.IsKeyboardFocusWithin;
                    }

                    Assert.IsTrue(reachedLeftPane, $"{direction} navigation skipped the left pane.");
                    Assert.IsTrue(reachedRightPane, $"{direction} navigation skipped the right pane.");
                }

                MenuItem fileMenu = (MenuItem)window.MainMenu.Items[0];
                Keyboard.Focus(fileMenu);
                Assert.IsTrue(fileMenu.IsKeyboardFocused);
            }
            finally
            {
                window.Close();
            }
        }

        /// <summary>
        /// Verifies that typing, Tab, Delete, Backspace and Cut cannot change a pane or its file.
        /// </summary>
        [STATestMethod]
        public void PanesRejectEditing()
        {
            byte[] alphaBefore = File.ReadAllBytes(this.alphaPath);

            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    await window.LoadFileAsync(PaneSelection.Left, this.alphaPath);
                    string textBefore = window.LeftFileContents.Text;
                    TextArea area = window.LeftFileContents.TextArea;

                    area.PerformTextInput("x");
                    area.PerformTextInput("\t");

                    window.LeftFileContents.SelectAll();
                    EditingCommands.Delete.Execute(null, area);
                    EditingCommands.Backspace.Execute(null, area);
                    ApplicationCommands.Cut.Execute(null, area);

                    Assert.AreEqual(textBefore, window.LeftFileContents.Text);
                }
                finally
                {
                    window.Close();
                }
            });

            CollectionAssert.AreEqual(alphaBefore, File.ReadAllBytes(this.alphaPath));
        }

        /// <summary>
        /// Verifies that two empty files show empty panes and compare as identical.
        /// </summary>
        [STATestMethod]
        public void EmptyFilesShowAsIdentical()
        {
            string emptyLeft = Path.Combine(this.testFolder, "empty-left.txt");
            string emptyRight = Path.Combine(this.testFolder, "empty-right.txt");
            File.WriteAllText(emptyLeft, string.Empty);
            File.WriteAllText(emptyRight, string.Empty);

            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    await window.LoadFileAsync(PaneSelection.Left, emptyLeft);
                    await window.LoadFileAsync(PaneSelection.Right, emptyRight);

                    Assert.AreEqual(string.Empty, window.LeftFileContents.Text);
                    Assert.AreEqual(string.Empty, window.RightFileContents.Text);
                    Assert.AreEqual("Files are identical.", window.ComparisonStatus.Text);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Verifies that an empty file compared with a non-empty file is shown as different.
        /// </summary>
        [STATestMethod]
        public void EmptyAndNonEmptyFilesDiffer()
        {
            string emptyPath = Path.Combine(this.testFolder, "empty.txt");
            File.WriteAllText(emptyPath, string.Empty);

            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    await window.LoadFileAsync(PaneSelection.Left, emptyPath);
                    await window.LoadFileAsync(PaneSelection.Right, this.alphaPath);

                    Assert.AreEqual(string.Empty, window.LeftFileContents.Text);
                    Assert.AreEqual(File.ReadAllText(this.alphaPath), window.RightFileContents.Text);
                    StringAssert.StartsWith(window.ComparisonStatus.Text, "Files differ.");
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Verifies that files of different lengths, a line at the length limit and Unicode text
        /// are shown exactly as stored.
        /// </summary>
        [STATestMethod]
        public void PanesShowSourceTextExactly()
        {
            string longLinePath = Path.Combine(this.testFolder, "long-line.txt");
            string unicodePath = Path.Combine(this.testFolder, "unicode.txt");
            string longLineText = new string('x', 65_536) + "\r\nend\r\n";
            string unicodeText = "café naïve\r\n日本語のテキスト\r\nשלום עולם\r\ne\u0301 combining\r\nemoji 😀👍🏽\r\n";
            File.WriteAllText(longLinePath, longLineText);
            File.WriteAllText(unicodePath, unicodeText);

            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    await window.LoadFileAsync(PaneSelection.Left, this.alphaPath);
                    await window.LoadFileAsync(PaneSelection.Right, this.betaPath);
                    Assert.AreEqual(File.ReadAllText(this.alphaPath), window.LeftFileContents.Text);
                    Assert.AreEqual(File.ReadAllText(this.betaPath), window.RightFileContents.Text);
                    Assert.AreEqual(4, window.LeftFileContents.Document.LineCount);
                    Assert.AreEqual(5, window.RightFileContents.Document.LineCount);

                    await window.LoadFileAsync(PaneSelection.Left, longLinePath);
                    Assert.AreEqual(longLineText, window.LeftFileContents.Text);
                    Assert.AreEqual("Left · long-line.txt", window.LeftFileName.Text);

                    await window.LoadFileAsync(PaneSelection.Right, unicodePath);
                    Assert.AreEqual(unicodeText, window.RightFileContents.Text);
                    Assert.AreEqual("Right · unicode.txt", window.RightFileName.Text);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Gets whether a label is underlined.
        /// </summary>
        /// <param name="label">The label to check.</param>
        /// <returns><see langword="true" /> when the label has an underline; otherwise, <see langword="false" />.</returns>
        private static bool IsUnderlined(TextBlock label)
        {
            return label.TextDecorations is not null &&
                label.TextDecorations.Any(decoration => decoration.Location == TextDecorationLocation.Underline);
        }

        /// <summary>
        /// Shows a new window off-screen so it can take keyboard focus without covering other
        /// windows.
        /// </summary>
        /// <returns>The shown window.</returns>
        private static MainWindow ShowOffScreen()
        {
            MainWindow window = new MainWindow
            {
                WindowStartupLocation = WindowStartupLocation.Manual,
                Left = -10_000,
                Top = -10_000,
                ShowInTaskbar = false,
            };

            window.Show();
            window.Activate();
            return window;
        }
    }
}
