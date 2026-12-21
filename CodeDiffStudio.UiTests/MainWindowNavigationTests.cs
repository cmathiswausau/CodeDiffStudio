using System.IO;

namespace CodeDiffStudio.UiTests
{
    /// <summary>
    /// Contains tests for moving between difference blocks in the main window.
    /// </summary>
    [TestClass]
    public sealed class MainWindowNavigationTests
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
        /// Verifies that navigation is unavailable when the files are identical.
        /// </summary>
        [STATestMethod]
        public void NavigationIsDisabledForIdenticalFiles()
        {
            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    await window.LoadFileAsync(PaneSelection.Left, this.alphaPath);
                    await window.LoadFileAsync(PaneSelection.Right, this.alphaPath);

                    Assert.AreEqual("Files are identical.", window.ComparisonStatus.Text);
                    Assert.IsFalse(window.PreviousDifferenceButton.IsEnabled);
                    Assert.IsFalse(window.NextDifferenceButton.IsEnabled);

                    window.MoveToDifference(1);

                    Assert.AreEqual("No difference selected", window.DifferencePosition.Text);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Verifies that navigation is unavailable before a comparison exists.
        /// </summary>
        [STATestMethod]
        public void NavigationIsDisabledWithoutComparison()
        {
            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    await window.LoadFileAsync(PaneSelection.Left, this.alphaPath);

                    Assert.IsFalse(window.PreviousDifferenceButton.IsEnabled);
                    Assert.IsFalse(window.NextDifferenceButton.IsEnabled);
                    Assert.AreEqual("No difference selected", window.DifferencePosition.Text);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Verifies that Next starts at the first difference and wraps after the last one.
        /// </summary>
        [STATestMethod]
        public void NextSelectsFirstDifferenceAndWraps()
        {
            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    await window.LoadFileAsync(PaneSelection.Left, this.alphaPath);
                    await window.LoadFileAsync(PaneSelection.Right, this.betaPath);

                    Assert.IsTrue(window.NextDifferenceButton.IsEnabled);
                    Assert.AreEqual("No difference selected", window.DifferencePosition.Text);

                    window.MoveToDifference(1);
                    Assert.AreEqual("Difference 1 of 2", window.DifferencePosition.Text);

                    window.MoveToDifference(1);
                    Assert.AreEqual("Difference 2 of 2", window.DifferencePosition.Text);

                    window.MoveToDifference(1);
                    Assert.AreEqual("Difference 1 of 2", window.DifferencePosition.Text);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Verifies that Previous starts at the last difference and wraps before the first one.
        /// </summary>
        [STATestMethod]
        public void PreviousSelectsLastDifferenceAndWraps()
        {
            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow();

                try
                {
                    await window.LoadFileAsync(PaneSelection.Left, this.alphaPath);
                    await window.LoadFileAsync(PaneSelection.Right, this.betaPath);

                    window.MoveToDifference(-1);
                    Assert.AreEqual("Difference 2 of 2", window.DifferencePosition.Text);

                    window.MoveToDifference(-1);
                    Assert.AreEqual("Difference 1 of 2", window.DifferencePosition.Text);

                    window.MoveToDifference(-1);
                    Assert.AreEqual("Difference 2 of 2", window.DifferencePosition.Text);
                }
                finally
                {
                    window.Close();
                }
            });
        }
    }
}
