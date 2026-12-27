using System.IO;
using System.Windows;
using System.Windows.Input;
using CodeDiffStudio.Core;

namespace CodeDiffStudio.UiTests
{
    /// <summary>
    /// Contains tests for pressing Esc while a comparison is running.
    /// </summary>
    [TestClass]
    public sealed class MainWindowCancellationTests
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
        /// The path of the third test file.
        /// </summary>
        private string gammaPath = string.Empty;

        /// <summary>
        /// The temporary folder that holds this test's files.
        /// </summary>
        private string testFolder = string.Empty;

        /// <summary>
        /// Creates the files used by each test.
        /// </summary>
        [TestInitialize]
        public void CreateTestFiles()
        {
            this.testFolder = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}");
            Directory.CreateDirectory(this.testFolder);

            this.alphaPath = Path.Combine(this.testFolder, "alpha.txt");
            this.betaPath = Path.Combine(this.testFolder, "beta.txt");
            this.gammaPath = Path.Combine(this.testFolder, "gamma.txt");

            File.WriteAllText(this.alphaPath, "one\r\ntwo\r\n");
            File.WriteAllText(this.betaPath, "one\r\nTWO\r\n");
            File.WriteAllText(this.gammaPath, "completely\r\ndifferent\r\ntext\r\n");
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
        /// Verifies that Esc during Open keeps the previous files and comparison, even when the
        /// comparison still finishes, and that the file can be opened again afterward.
        /// </summary>
        [STATestMethod]
        public void EscapeDuringOpenKeepsPreviousComparison()
        {
            this.RunWithPausedComparison(
                window => window.LoadFileAsync(PaneSelection.Right, this.gammaPath),
                "Open cancelled. Showing previous comparison. Files differ. Difference blocks: 1.",
                async window =>
                {
                    await window.LoadFileAsync(PaneSelection.Right, this.gammaPath);
                    Assert.AreEqual("Right · gamma.txt", window.RightFileName.Text);
                    Assert.AreEqual(File.ReadAllText(this.gammaPath), window.RightFileContents.Text);
                });
        }

        /// <summary>
        /// Verifies that Esc during Refresh keeps the text and comparison that were showing, and
        /// that Refresh works again afterward.
        /// </summary>
        [STATestMethod]
        public void EscapeDuringRefreshKeepsPreviousComparison()
        {
            this.RunWithPausedComparison(
                window =>
                {
                    File.Copy(this.alphaPath, this.betaPath, true);
                    return window.RefreshFilesAsync();
                },
                "Refresh cancelled. Showing previous comparison. Files differ. Difference blocks: 1.",
                async window =>
                {
                    await window.RefreshFilesAsync();
                    Assert.AreEqual("Files are identical.", window.ComparisonStatus.Text);
                });
        }

        /// <summary>
        /// Presses Esc in a window that is shown off-screen.
        /// </summary>
        /// <param name="window">The window that receives the key.</param>
        private static void PressEscape(MainWindow window)
        {
            window.RaiseEvent(
                new KeyEventArgs(
                    Keyboard.PrimaryDevice,
                    PresentationSource.FromVisual(window),
                    0,
                    Key.Escape)
                {
                    RoutedEvent = Keyboard.PreviewKeyDownEvent,
                });
        }

        /// <summary>
        /// Compares two files, starts an operation whose comparison pauses, and presses Esc during
        /// the pause. Then checks that nothing changed and that the window can be used again.
        /// </summary>
        /// <param name="operation">The operation to cancel.</param>
        /// <param name="expectedStatus">The status expected after Esc.</param>
        /// <param name="tryAgain">Repeats the operation without cancelling it.</param>
        private void RunWithPausedComparison(
            Func<MainWindow, Task> operation,
            string expectedStatus,
            Func<MainWindow, Task> tryAgain)
        {
            using PausingComparer comparer = new PausingComparer();

            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow(new TextFileReader(), comparer)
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
                    await window.LoadFileAsync(PaneSelection.Left, this.alphaPath);
                    await window.LoadFileAsync(PaneSelection.Right, this.betaPath);

                    comparer.PauseNextComparison = true;
                    Task cancelledOperation = operation(window);
                    await comparer.Paused;

                    PressEscape(window);
                    comparer.Continue();
                    await cancelledOperation;

                    Assert.AreEqual(expectedStatus, window.ComparisonStatus.Text);
                    Assert.AreEqual("Left · alpha.txt", window.LeftFileName.Text);
                    Assert.AreEqual("Right · beta.txt", window.RightFileName.Text);
                    Assert.AreEqual("one\r\ntwo\r\n", window.LeftFileContents.Text);
                    Assert.AreEqual("one\r\nTWO\r\n", window.RightFileContents.Text);
                    Assert.IsTrue(window.NextDifferenceButton.IsEnabled);

                    await tryAgain(window);
                }
                finally
                {
                    comparer.Continue();
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Compares files normally, but can pause one comparison until a test lets it finish. It
        /// ignores cancellation, so it returns a result that the window no longer wants.
        /// </summary>
        private sealed class PausingComparer : IFileComparer, IDisposable
        {
            /// <summary>
            /// Does the actual comparing.
            /// </summary>
            private readonly FileComparer comparer = new FileComparer();

            /// <summary>
            /// Holds the paused comparison until the test lets it finish.
            /// </summary>
            private readonly ManualResetEventSlim gate = new ManualResetEventSlim();

            /// <summary>
            /// Reports that the comparison has paused.
            /// </summary>
            private readonly TaskCompletionSource paused = new TaskCompletionSource();

            /// <summary>
            /// Gets a task that completes when the comparison has paused.
            /// </summary>
            public Task Paused => this.paused.Task;

            /// <summary>
            /// Gets or sets a value indicating whether the next comparison pauses.
            /// </summary>
            public bool PauseNextComparison { get; set; }

            /// <summary>
            /// Compares text exactly, pausing first if a pause was requested.
            /// </summary>
            /// <param name="originalText">The original file text.</param>
            /// <param name="newText">The new file text.</param>
            /// <param name="cancellationToken">The token, which this comparer ignores.</param>
            /// <returns>The completed comparison results.</returns>
            public ComparisonResults CompareText(
                string originalText,
                string newText,
                CancellationToken cancellationToken = default)
            {
                return this.CompareText(
                    originalText,
                    newText,
                    ComparisonRules.Exact,
                    cancellationToken);
            }

            /// <summary>
            /// Compares text under the given rules, pausing first if a pause was requested.
            /// </summary>
            /// <param name="originalText">The original file text.</param>
            /// <param name="newText">The new file text.</param>
            /// <param name="rules">The differences to ignore.</param>
            /// <param name="cancellationToken">The token, which this comparer ignores.</param>
            /// <returns>The completed comparison results.</returns>
            public ComparisonResults CompareText(
                string originalText,
                string newText,
                ComparisonRules rules,
                CancellationToken cancellationToken = default)
            {
                if (this.PauseNextComparison)
                {
                    this.PauseNextComparison = false;
                    this.paused.SetResult();
                    this.gate.Wait(TimeSpan.FromSeconds(10), CancellationToken.None);
                }

                return this.comparer.CompareText(originalText, newText, rules, CancellationToken.None);
            }

            /// <summary>
            /// Lets the paused comparison finish.
            /// </summary>
            public void Continue()
            {
                this.gate.Set();
            }

            /// <summary>
            /// Releases the gate that holds the paused comparison.
            /// </summary>
            public void Dispose()
            {
                this.gate.Dispose();
            }
        }
    }
}