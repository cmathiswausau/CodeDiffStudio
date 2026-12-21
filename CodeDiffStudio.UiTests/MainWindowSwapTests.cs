using System.IO;

namespace CodeDiffStudio.UiTests
{
    /// <summary>
    /// Contains tests for Swap Left/Right in the main window.
    /// </summary>
    [TestClass]
    public sealed class MainWindowSwapTests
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
        /// Verifies that swapping does not change the files on disk.
        /// </summary>
        [STATestMethod]
        public void SwapDoesNotChangeSourceFiles()
        {
            byte[] alphaBefore = File.ReadAllBytes(this.alphaPath);
            byte[] betaBefore = File.ReadAllBytes(this.betaPath);

            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    await window.LoadFileAsync(PaneSelection.Left, this.alphaPath);
                    await window.LoadFileAsync(PaneSelection.Right, this.betaPath);
                    await window.SwapFilesAsync();
                }
                finally
                {
                    window.Close();
                }
            });

            CollectionAssert.AreEqual(alphaBefore, File.ReadAllBytes(this.alphaPath));
            CollectionAssert.AreEqual(betaBefore, File.ReadAllBytes(this.betaPath));
        }

        /// <summary>
        /// Verifies that swapping two files exchanges the panes and compares again.
        /// </summary>
        [STATestMethod]
        public void SwapExchangesBothFilesAndCompares()
        {
            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    await window.LoadFileAsync(PaneSelection.Left, this.alphaPath);
                    await window.LoadFileAsync(PaneSelection.Right, this.betaPath);

                    await window.SwapFilesAsync();

                    Assert.AreEqual("Left · beta.txt", window.LeftFileName.Text);
                    Assert.AreEqual("Right · alpha.txt", window.RightFileName.Text);
                    StringAssert.Contains(window.LeftFileContents.Text, "TWO");
                    StringAssert.Contains(window.RightFileContents.Text, "two");
                    StringAssert.StartsWith(window.ComparisonStatus.Text, "Files differ.");
                    Assert.IsTrue(window.SwapButton.IsEnabled);
                    Assert.IsTrue(window.RefreshButton.IsEnabled);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Verifies that Swap is unavailable while another file operation is running.
        /// </summary>
        [STATestMethod]
        public void SwapIsDisabledWhileLoading()
        {
            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    await window.LoadFileAsync(PaneSelection.Left, this.alphaPath);

                    Task loading = window.LoadFileAsync(PaneSelection.Right, this.betaPath);
                    Assert.IsFalse(window.SwapButton.IsEnabled);
                    Assert.IsFalse(window.SwapMenuItem.IsEnabled);
                    await loading;

                    Assert.IsTrue(window.SwapButton.IsEnabled);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Verifies that Swap is unavailable until a file is loaded.
        /// </summary>
        [STATestMethod]
        public void SwapIsDisabledWithNoFiles()
        {
            MainWindow window = new MainWindow();

            try
            {
                Assert.IsFalse(window.SwapButton.IsEnabled);
                Assert.IsFalse(window.SwapMenuItem.IsEnabled);
            }
            finally
            {
                window.Close();
            }
        }

        /// <summary>
        /// Verifies that the selected difference stays selected after a swap.
        /// </summary>
        [STATestMethod]
        public void SwapKeepsSelectedDifference()
        {
            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    await window.LoadFileAsync(PaneSelection.Left, this.alphaPath);
                    await window.LoadFileAsync(PaneSelection.Right, this.betaPath);
                    window.MoveToDifference(1);
                    window.MoveToDifference(1);
                    Assert.AreEqual("Difference 2 of 2", window.DifferencePosition.Text);

                    await window.SwapFilesAsync();

                    Assert.AreEqual("Difference 2 of 2", window.DifferencePosition.Text);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Verifies that a single loaded file moves to the other pane.
        /// </summary>
        [STATestMethod]
        public void SwapMovesSingleFileToOtherPane()
        {
            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    await window.LoadFileAsync(PaneSelection.Left, this.alphaPath);
                    Assert.IsTrue(window.SwapButton.IsEnabled);

                    await window.SwapFilesAsync();

                    Assert.AreEqual("Left · No file selected", window.LeftFileName.Text);
                    Assert.AreEqual("Right · alpha.txt", window.RightFileName.Text);
                    Assert.AreEqual(string.Empty, window.LeftFileContents.Text);
                    StringAssert.StartsWith(window.RightFileContents.Text, "one");
                    Assert.IsFalse(window.RefreshButton.IsEnabled);
                    Assert.AreEqual("Open two files to compare.", window.ComparisonStatus.Text);
                }
                finally
                {
                    window.Close();
                }
            });
        }
    }
}
