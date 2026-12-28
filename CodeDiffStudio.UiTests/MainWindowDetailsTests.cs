using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Automation.Peers;
using CodeDiffStudio.Core;

namespace CodeDiffStudio.UiTests
{
    /// <summary>
    /// Contains tests for the encoding and line endings shown above each pane.
    /// </summary>
    [TestClass]
    public sealed class MainWindowDetailsTests
    {
        /// <summary>
        /// The details expected for the first file.
        /// </summary>
        private const string AlphaDetails = "UTF-8 · No BOM · LF line endings";

        /// <summary>
        /// The details expected for the second file.
        /// </summary>
        private const string BetaDetails = "UTF-16 LE · BOM · Mixed line endings";

        /// <summary>
        /// The result expected when identical text is stored differently.
        /// </summary>
        private const string DifferentStorage =
            "Text is identical, but the files are not. Their encoding or BOM is different.";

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
        /// Creates two files with different encodings and line endings.
        /// </summary>
        [TestInitialize]
        public void CreateTestFiles()
        {
            this.testFolder = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}");
            Directory.CreateDirectory(this.testFolder);
            this.alphaPath = Path.Combine(this.testFolder, "alpha.txt");
            this.betaPath = Path.Combine(this.testFolder, "beta.txt");
            File.WriteAllText(this.alphaPath, "one\ntwo\n");
            File.WriteAllText(this.betaPath, "one\r\ntwo\n", Encoding.Unicode);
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
        /// Verifies that the details appear only once a file is open, and move with it on Swap.
        /// </summary>
        [STATestMethod]
        public void DetailsFollowTheirFile()
        {
            Run(async window =>
            {
                Assert.AreEqual(Visibility.Collapsed, window.LeftFileDetails.Visibility);

                await window.LoadFileAsync(PaneSelection.Left, this.alphaPath);
                Assert.AreEqual(Visibility.Visible, window.LeftFileDetails.Visibility);
                Assert.AreEqual(Visibility.Collapsed, window.RightFileDetails.Visibility);

                await window.SwapFilesAsync();
                Assert.AreEqual(Visibility.Collapsed, window.LeftFileDetails.Visibility);
                Assert.AreEqual(AlphaDetails, window.RightFileDetails.Text);

                await window.LoadFileAsync(PaneSelection.Left, this.betaPath);
                Assert.AreEqual(BetaDetails, window.LeftFileDetails.Text);

                await window.SwapFilesAsync();
                Assert.AreEqual(AlphaDetails, window.LeftFileDetails.Text);
                Assert.AreEqual(BetaDetails, window.RightFileDetails.Text);
            });
        }

        /// <summary>
        /// Verifies that Refresh updates the details, and that a failed Refresh changes neither pane.
        /// </summary>
        [STATestMethod]
        public void RefreshUpdatesDetailsOnlyWhenItSucceeds()
        {
            Run(async window =>
            {
                await window.LoadFileAsync(PaneSelection.Left, this.alphaPath);
                await window.LoadFileAsync(PaneSelection.Right, this.betaPath);

                File.WriteAllText(this.alphaPath, "one", new UTF8Encoding(true));
                byte[] betaBytes = File.ReadAllBytes(this.betaPath);
                File.WriteAllBytes(this.betaPath, [0xC3, 0x28]);
                await window.RefreshFilesAsync();
                Assert.AreEqual(AlphaDetails, window.LeftFileDetails.Text);
                Assert.AreEqual(BetaDetails, window.RightFileDetails.Text);

                File.WriteAllBytes(this.betaPath, betaBytes);
                await window.RefreshFilesAsync();
                Assert.AreEqual("UTF-8 · BOM · No line endings", window.LeftFileDetails.Text);
                Assert.AreEqual(BetaDetails, window.RightFileDetails.Text);
            });
        }

        /// <summary>
        /// Verifies that a file that cannot be read keeps the details of the open file.
        /// </summary>
        [STATestMethod]
        public void RejectedFileKeepsDetails()
        {
            Run(async window =>
            {
                await window.LoadFileAsync(PaneSelection.Left, this.alphaPath);
                File.WriteAllBytes(this.betaPath, [0xC3, 0x28]);
                await window.LoadFileAsync(PaneSelection.Left, this.betaPath);

                Assert.AreEqual("Left · alpha.txt", window.LeftFileName.Text);
                Assert.AreEqual(AlphaDetails, window.LeftFileDetails.Text);
            });
        }

        /// <summary>
        /// Verifies that the details can take keyboard focus, have a screen reader name, cannot be
        /// edited, and wrap instead of being cut off in the narrowest pane.
        /// </summary>
        [STATestMethod]
        public void DetailsAreReadableInNarrowPane()
        {
            Run(async window =>
            {
                await window.LoadFileAsync(PaneSelection.Left, this.betaPath);
                window.PaneSplitter.Focus();
                System.Windows.Controls.Grid grid = (System.Windows.Controls.Grid)window.Content;
                grid.ColumnDefinitions[0].Width = new GridLength(160);
                window.UpdateLayout();

                Assert.IsTrue(window.LeftFileDetails.Focusable && window.LeftFileDetails.IsTabStop);
                Assert.IsTrue(window.LeftFileDetails.IsReadOnly);
                Assert.IsGreaterThan(1, window.LeftFileDetails.LineCount);
                Assert.IsLessThanOrEqualTo(
                    window.LeftFileDetails.ActualHeight + 1,
                    window.LeftFileDetails.ExtentHeight);

                AutomationPeer peer =
                    UIElementAutomationPeer.CreatePeerForElement(window.LeftFileDetails);
                Assert.AreEqual("Left file encoding and line endings", peer.GetName());
            });
        }

        /// <summary>
        /// Verifies that the result says when identical text is stored with a different encoding or
        /// byte-order mark, and that the message stays after a rule change, Swap and Refresh.
        /// </summary>
        /// <param name="rightCodePage">The code page of the right file.</param>
        /// <param name="hasMark">Whether the right file starts with a byte-order mark.</param>
        /// <param name="expected">The expected result.</param>
        [STATestMethod]
        [DataRow(65001, false, "Text is identical.")]
        [DataRow(65001, true, DifferentStorage)]
        [DataRow(1200, true, DifferentStorage)]
        public void IdenticalTextResultMentionsStorage(int rightCodePage, bool hasMark, string expected)
        {
            Encoding encoding = Encoding.GetEncoding(rightCodePage);
            byte[] mark = hasMark ? encoding.GetPreamble() : [];
            File.WriteAllBytes(this.betaPath, [.. mark, .. encoding.GetBytes("one\ntwo\n")]);

            Run(async window =>
            {
                await window.LoadFileAsync(PaneSelection.Left, this.alphaPath);
                await window.LoadFileAsync(PaneSelection.Right, this.betaPath);
                Assert.AreEqual(expected, window.ComparisonStatus.Text);

                await window.ChangeRulesAsync(new ComparisonRules { IgnoreCase = true });
                Assert.AreEqual(expected, window.ComparisonStatus.Text);

                await window.SwapFilesAsync();
                Assert.AreEqual(expected, window.ComparisonStatus.Text);

                await window.RefreshFilesAsync();
                Assert.AreEqual(expected, window.ComparisonStatus.Text);
            });
        }

        /// <summary>
        /// Verifies that both details explain that identical text can have different bytes.
        /// </summary>
        [STATestMethod]
        public void DetailsExplainIdenticalText()
        {
            Run(window =>
            {
                foreach (System.Windows.Controls.TextBox details in
                    new[] { window.LeftFileDetails, window.RightFileDetails })
                {
                    AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(details);
                    StringAssert.Contains(peer.GetHelpText(), "can still have different bytes");
                    Assert.AreEqual(peer.GetHelpText(), details.ToolTip);
                }

                return Task.CompletedTask;
            });
        }

        /// <summary>
        /// Runs a test with a window shown outside the visible screen.
        /// </summary>
        /// <param name="test">The test body, which receives the window.</param>
        private static void Run(Func<MainWindow, Task> test)
        {
            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow
                {
                    WindowStartupLocation = WindowStartupLocation.Manual,
                    Left = -10_000,
                    Top = -10_000,
                    Width = 640,
                    ShowActivated = false,
                    ShowInTaskbar = false,
                };

                try
                {
                    window.Show();
                    await test(window);
                }
                finally
                {
                    window.Close();
                }
            });
        }
    }
}
