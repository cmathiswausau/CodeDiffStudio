using System.IO;

namespace CodeDiffStudio.UiTests
{
    /// <summary>
    /// Contains tests for Refresh in the main window.
    /// </summary>
    [TestClass]
    public sealed class MainWindowRefreshTests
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
        /// Verifies that Refresh is unavailable until a file is loaded.
        /// </summary>
        [STATestMethod]
        public void RefreshIsDisabledUntilAFileLoads()
        {
            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    Assert.IsFalse(window.RefreshButton.IsEnabled);
                    Assert.IsFalse(window.RefreshMenuItem.IsEnabled);

                    await window.LoadFileAsync(PaneSelection.Left, this.alphaPath);
                    Assert.IsTrue(window.RefreshButton.IsEnabled);
                    Assert.IsTrue(window.RefreshMenuItem.IsEnabled);

                    await window.LoadFileAsync(PaneSelection.Right, this.betaPath);
                    Assert.IsTrue(window.RefreshButton.IsEnabled);
                    Assert.IsTrue(window.RefreshMenuItem.IsEnabled);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Verifies that Refresh is unavailable while another file operation is running.
        /// </summary>
        [STATestMethod]
        public void RefreshIsDisabledWhileLoading()
        {
            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    await window.LoadFileAsync(PaneSelection.Left, this.alphaPath);
                    await window.LoadFileAsync(PaneSelection.Right, this.betaPath);

                    Task loading = window.LoadFileAsync(PaneSelection.Right, this.alphaPath);
                    Assert.IsFalse(window.RefreshButton.IsEnabled);
                    Assert.IsFalse(window.RefreshMenuItem.IsEnabled);
                    await loading;

                    Assert.IsTrue(window.RefreshButton.IsEnabled);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Verifies that Refresh keeps the previous comparison when a file can no longer be read.
        /// </summary>
        [STATestMethod]
        public void RefreshKeepsPreviousComparisonWhenFileIsMissing()
        {
            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    await window.LoadFileAsync(PaneSelection.Left, this.alphaPath);
                    await window.LoadFileAsync(PaneSelection.Right, this.betaPath);
                    File.Delete(this.alphaPath);

                    await window.RefreshFilesAsync();

                    string status = window.ComparisonStatus.Text;
                    StringAssert.StartsWith(
                        status,
                        "Showing previous comparison. Files differ. Difference blocks: 2.");
                    StringAssert.Contains(status, "Couldn't reload the file:");
                    StringAssert.Contains(status, this.alphaPath);
                    StringAssert.Contains(window.LeftFileContents.Text, "two");
                    Assert.AreEqual("Left · alpha.txt", window.LeftFileName.Text);
                    Assert.IsTrue(window.RefreshButton.IsEnabled);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Verifies that Refresh keeps a single file's text when the file can no longer be read.
        /// </summary>
        [STATestMethod]
        public void RefreshKeepsSingleFileWhenFileIsMissing()
        {
            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    await window.LoadFileAsync(PaneSelection.Right, this.betaPath);
                    File.Delete(this.betaPath);

                    await window.RefreshFilesAsync();

                    string status = window.ComparisonStatus.Text;
                    StringAssert.StartsWith(status, "Couldn't reload the file:");
                    StringAssert.Contains(status, this.betaPath);
                    StringAssert.Contains(window.RightFileContents.Text, "TWO");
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
        /// Verifies that Refresh reloads a single file from either pane and leaves the other pane empty.
        /// </summary>
        [STATestMethod]
        public void RefreshReloadsSingleFileInEitherPane()
        {
            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    await window.LoadFileAsync(PaneSelection.Left, this.alphaPath);
                    File.WriteAllText(this.alphaPath, "first change\r\n");

                    await window.RefreshFilesAsync();

                    Assert.AreEqual("first change\r\n", window.LeftFileContents.Text);
                    Assert.AreEqual("Left · alpha.txt", window.LeftFileName.Text);
                    Assert.AreEqual("Right · No file selected", window.RightFileName.Text);
                    Assert.AreEqual("Open two files to compare.", window.ComparisonStatus.Text);

                    // Swap moves the file to the right pane.
                    await window.SwapFilesAsync();
                    File.WriteAllText(this.alphaPath, "second change\r\n");

                    await window.RefreshFilesAsync();

                    Assert.AreEqual("second change\r\n", window.RightFileContents.Text);
                    Assert.AreEqual(string.Empty, window.LeftFileContents.Text);
                    Assert.AreEqual("Open two files to compare.", window.ComparisonStatus.Text);
                    Assert.AreEqual("second change\r\n", File.ReadAllText(this.alphaPath));
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Verifies that Refresh reloads changed files and compares them again.
        /// </summary>
        [STATestMethod]
        public void RefreshShowsChangesMadeOnDisk()
        {
            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    await window.LoadFileAsync(PaneSelection.Left, this.alphaPath);
                    await window.LoadFileAsync(PaneSelection.Right, this.betaPath);
                    StringAssert.StartsWith(window.ComparisonStatus.Text, "Files differ.");

                    File.WriteAllText(this.alphaPath, "one\r\nTWO\r\nthree\r\nfour\r\n");

                    await window.RefreshFilesAsync();

                    Assert.AreEqual("Files are identical.", window.ComparisonStatus.Text);
                    StringAssert.Contains(window.LeftFileContents.Text, "TWO");
                    Assert.IsFalse(window.NextDifferenceButton.IsEnabled);
                }
                finally
                {
                    window.Close();
                }
            });
        }
    }
}
