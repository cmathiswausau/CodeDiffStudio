namespace CodeDiffStudio.UiTests
{
    /// <summary>
    /// Contains tests for the state of a newly opened main window.
    /// </summary>
    [STATestClass]
    public sealed class MainWindowStartupTests
    {
        /// <summary>
        /// Verifies that only the Open commands are available before any file is loaded.
        /// </summary>
        [TestMethod]
        public void NewWindowEnablesOnlyOpenCommands()
        {
            MainWindow window = new MainWindow();

            try
            {
                Assert.IsTrue(window.OpenLeftButton.IsEnabled);
                Assert.IsTrue(window.OpenRightButton.IsEnabled);
                Assert.IsTrue(window.OpenLeftMenuItem.IsEnabled);
                Assert.IsTrue(window.OpenRightMenuItem.IsEnabled);

                Assert.IsFalse(window.RefreshButton.IsEnabled);
                Assert.IsFalse(window.RefreshMenuItem.IsEnabled);
                Assert.IsFalse(window.SwapButton.IsEnabled);
                Assert.IsFalse(window.SwapMenuItem.IsEnabled);
                Assert.IsFalse(window.PreviousDifferenceButton.IsEnabled);
                Assert.IsFalse(window.NextDifferenceButton.IsEnabled);
            }
            finally
            {
                window.Close();
            }
        }

        /// <summary>
        /// Verifies that both panes start empty with the opening status message.
        /// </summary>
        [TestMethod]
        public void NewWindowShowsEmptyPanes()
        {
            MainWindow window = new MainWindow();

            try
            {
                Assert.AreEqual("Left · No file selected", window.LeftFileName.Text);
                Assert.AreEqual("Right · No file selected", window.RightFileName.Text);
                Assert.AreEqual(string.Empty, window.LeftFileContents.Text);
                Assert.AreEqual(string.Empty, window.RightFileContents.Text);
                Assert.AreEqual("Open two files to compare.", window.ComparisonStatus.Text);
            }
            finally
            {
                window.Close();
            }
        }
    }
}
