using System.IO;
using System.Text;

namespace CodeDiffStudio.UiTests
{
    /// <summary>
    /// Contains tests for file loading and comparison errors in the main window.
    /// </summary>
    [TestClass]
    public sealed class MainWindowErrorTests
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
        /// The path of a file that is not valid UTF-8 text.
        /// </summary>
        private string invalidTextPath = string.Empty;

        /// <summary>
        /// The temporary folder that holds this test's files.
        /// </summary>
        private string testFolder = string.Empty;

        /// <summary>
        /// Creates two small files that differ in two places and one file with invalid text.
        /// </summary>
        [TestInitialize]
        public void CreateTestFiles()
        {
            this.testFolder = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}");
            Directory.CreateDirectory(this.testFolder);

            this.alphaPath = Path.Combine(this.testFolder, "alpha.txt");
            this.betaPath = Path.Combine(this.testFolder, "beta.txt");
            this.invalidTextPath = Path.Combine(this.testFolder, "invalid.txt");

            File.WriteAllText(this.alphaPath, "one\r\ntwo\r\nthree\r\n");
            File.WriteAllText(this.betaPath, "one\r\nTWO\r\nthree\r\nfour\r\n");

            // 0xC3 starts a two-byte UTF-8 character, but 0x28 cannot follow it.
            File.WriteAllBytes(this.invalidTextPath, new byte[] { 0x6F, 0x6B, 0xC3, 0x28, 0x0D, 0x0A });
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
        /// Verifies that an invalid file shows an error naming it and keeps the previous comparison.
        /// </summary>
        [STATestMethod]
        public void InvalidFileKeepsPreviousComparison()
        {
            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    await window.LoadFileAsync(PaneSelection.Left, this.alphaPath);
                    await window.LoadFileAsync(PaneSelection.Right, this.betaPath);

                    await window.LoadFileAsync(PaneSelection.Left, this.invalidTextPath);

                    string status = window.ComparisonStatus.Text;
                    StringAssert.StartsWith(
                        status,
                        "Showing previous comparison. Files differ. Difference blocks: 2.");
                    StringAssert.Contains(status, "Couldn't open the file:");
                    StringAssert.Contains(status, this.invalidTextPath);
                    StringAssert.Contains(status, "invalid text for its encoding");
                    Assert.AreEqual("Left · alpha.txt", window.LeftFileName.Text);
                    StringAssert.Contains(window.LeftFileContents.Text, "two");
                    Assert.IsTrue(window.NextDifferenceButton.IsEnabled);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Verifies that a missing file shows an error naming it and leaves the pane empty.
        /// </summary>
        [STATestMethod]
        public void MissingFileShowsErrorNamingFile()
        {
            string missingPath = Path.Combine(this.testFolder, "missing.txt");

            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    await window.LoadFileAsync(PaneSelection.Left, missingPath);

                    string status = window.ComparisonStatus.Text;
                    StringAssert.StartsWith(status, "Couldn't open the file:");
                    StringAssert.Contains(status, missingPath);
                    Assert.AreEqual("Left · No file selected", window.LeftFileName.Text);
                    Assert.AreEqual(string.Empty, window.LeftFileContents.Text);
                    Assert.IsTrue(window.OpenLeftButton.IsEnabled);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Verifies that a file over the size limit is rejected with the limit in the message.
        /// </summary>
        [STATestMethod]
        public void OversizedFileShowsSizeLimit()
        {
            string largePath = Path.Combine(this.testFolder, "large.txt");
            string line = new string('a', 99) + "\n";
            StringBuilder text = new StringBuilder();

            while (text.Length <= 1024 * 1024)
            {
                text.Append(line);
            }

            File.WriteAllText(largePath, text.ToString());

            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    await window.LoadFileAsync(PaneSelection.Left, largePath);

                    string status = window.ComparisonStatus.Text;
                    StringAssert.Contains(status, "Couldn't open the file:");
                    StringAssert.Contains(status, largePath);
                    StringAssert.Contains(status, "exceeds the 1 MiB size limit");
                    Assert.AreEqual("Left · No file selected", window.LeftFileName.Text);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Verifies that opening a valid file after an error succeeds and clears the error.
        /// </summary>
        [STATestMethod]
        public void RetryWithValidFileClearsError()
        {
            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    await window.LoadFileAsync(PaneSelection.Left, this.alphaPath);
                    await window.LoadFileAsync(PaneSelection.Right, this.invalidTextPath);
                    StringAssert.Contains(window.ComparisonStatus.Text, "Couldn't open the file:");

                    await window.LoadFileAsync(PaneSelection.Right, this.betaPath);

                    Assert.AreEqual("Files differ. Difference blocks: 2.", window.ComparisonStatus.Text);
                    Assert.AreEqual("Right · beta.txt", window.RightFileName.Text);
                    Assert.IsTrue(window.RefreshButton.IsEnabled);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Verifies that files with too many lines to compare show the line limit message and keep
        /// the pane's previous file.
        /// </summary>
        [STATestMethod]
        public void TooManyLinesShowsComparisonLimit()
        {
            string longLeftPath = Path.Combine(this.testFolder, "long-left.txt");
            string longRightPath = Path.Combine(this.testFolder, "long-right.txt");
            File.WriteAllLines(longLeftPath, Enumerable.Range(1, 1001).Select(i => $"left {i}"));
            File.WriteAllLines(longRightPath, Enumerable.Range(1, 1001).Select(i => $"right {i}"));

            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    await window.LoadFileAsync(PaneSelection.Left, longLeftPath);
                    await window.LoadFileAsync(PaneSelection.Right, this.betaPath);

                    await window.LoadFileAsync(PaneSelection.Right, longRightPath);

                    string status = window.ComparisonStatus.Text;
                    StringAssert.Contains(status, "Couldn't compare the selected file with the other pane:");
                    StringAssert.Contains(status, longRightPath);
                    StringAssert.Contains(status, "too many lines to compare");
                    Assert.AreEqual("Right · beta.txt", window.RightFileName.Text);
                }
                finally
                {
                    window.Close();
                }
            });
        }
    }
}
