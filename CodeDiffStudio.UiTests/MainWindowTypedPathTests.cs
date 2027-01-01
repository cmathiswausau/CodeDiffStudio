using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using CodeDiffStudio.Core;

namespace CodeDiffStudio.UiTests
{
    /// <summary>
    /// Contains tests for opening a file by typing or pasting its path.
    /// </summary>
    [TestClass]
    public sealed class MainWindowTypedPathTests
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
        /// Creates two files that differ.
        /// </summary>
        [TestInitialize]
        public void CreateTestFiles()
        {
            this.testFolder = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}");
            Directory.CreateDirectory(this.testFolder);
            this.alphaPath = Path.Combine(this.testFolder, "alpha.txt");
            this.betaPath = Path.Combine(this.testFolder, "beta file.txt");
            File.WriteAllText(this.alphaPath, "one\r\ntwo\r\n");
            File.WriteAllText(this.betaPath, "one\r\nTWO\r\n");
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
        /// Verifies that Enter loads each typed path into its own pane, with or without quotes, and
        /// that the files are then compared.
        /// </summary>
        [STATestMethod]
        public void EnterLoadsTypedPaths()
        {
            RunInWindow(async window =>
            {
                await TypeAndPressAsync(window, window.LeftFilePath, this.alphaPath, Key.Enter);
                Assert.AreEqual("Left · alpha.txt", window.LeftFileName.Text);
                Assert.AreEqual("Right · No file selected", window.RightFileName.Text);
                Assert.AreEqual(this.alphaPath, window.LeftFilePath.Text);

                await TypeAndPressAsync(window, window.RightFilePath, $" \"{this.betaPath}\" ", Key.Enter);
                Assert.AreEqual("Right · beta file.txt", window.RightFileName.Text);
                Assert.AreEqual(this.betaPath, window.RightFilePath.Text);
                Assert.AreEqual(this.betaPath, window.RightFilePath.Tag);
                Assert.AreEqual(this.betaPath, window.RightFilePath.ToolTip);
                Assert.AreEqual("Files differ. Difference blocks: 1.", window.ComparisonStatus.Text);
            });
        }

        /// <summary>
        /// Verifies that a path that cannot be opened shows an error and keeps the files and the
        /// comparison.
        /// </summary>
        /// <param name="typedPath">The typed path. {0} stands for the test folder.</param>
        /// <param name="advice">The advice the error should give.</param>
        [STATestMethod]
        [DataRow(@"{0}\missing.txt", "Try opening the file again", DisplayName = "Missing file")]
        [DataRow(@"{0}\missing\file.txt", "Try opening the file again", DisplayName = "Missing folder")]
        [DataRow(@"{0}\a<b>|?.txt", "Try opening the file again", DisplayName = "Invalid characters")]
        [DataRow(@"{0}\alpha.txt\", "Try opening the file again", DisplayName = "File with a backslash")]
        [DataRow(@"\\.\NUL", "Try opening the file again", DisplayName = "Windows device name")]
        [DataRow("alpha.txt", "Enter the full path", DisplayName = "No folder")]
        [DataRow(@"\alpha.txt", "Enter the full path", DisplayName = "No drive")]
        public void BadPathKeepsComparison(string typedPath, string advice)
        {
            string path = typedPath.Replace("{0}", this.testFolder);

            RunInWindow(async window =>
            {
                await window.LoadFileAsync(PaneSelection.Left, this.alphaPath);
                await window.LoadFileAsync(PaneSelection.Right, this.betaPath);

                await TypeAndPressAsync(window, window.LeftFilePath, path, Key.Enter);

                string status = window.ComparisonStatus.Text;
                StringAssert.StartsWith(
                    status,
                    "Showing previous comparison. Files differ. Difference blocks: 1.");
                StringAssert.Contains(status, $"Couldn't open the file:\n{path}\n{advice}");
                Assert.AreEqual("Left · alpha.txt", window.LeftFileName.Text);
                Assert.AreEqual(this.alphaPath, window.LeftFilePath.Tag);
                StringAssert.EndsWith(window.LeftFilePath.Text, "alpha.txt");
                StringAssert.Contains(window.LeftFileContents.Text, "two");
            });
        }

        /// <summary>
        /// Verifies that Escape restores the loaded file's path, or an empty box when there is no
        /// file, without loading anything.
        /// </summary>
        [STATestMethod]
        public void EscapeRestoresLoadedPath()
        {
            RunInWindow(async window =>
            {
                await window.LoadFileAsync(PaneSelection.Left, this.alphaPath);

                await TypeAndPressAsync(window, window.LeftFilePath, this.betaPath, Key.Escape);
                Assert.AreEqual(this.alphaPath, window.LeftFilePath.Text);
                Assert.AreEqual(this.alphaPath, window.LeftFilePath.SelectedText);
                Assert.AreEqual("Left · alpha.txt", window.LeftFileName.Text);

                await TypeAndPressAsync(window, window.RightFilePath, this.betaPath, Key.Escape);
                Assert.AreEqual(string.Empty, window.RightFilePath.Text);
                Assert.AreEqual("Right · No file selected", window.RightFileName.Text);
            });
        }

        /// <summary>
        /// Verifies that a typed path stays while the window resizes, and is discarded when the box
        /// loses focus without Enter.
        /// </summary>
        [STATestMethod]
        public void TypedPathStaysUntilFocusLeaves()
        {
            RunInWindow(async window =>
            {
                await window.LoadFileAsync(PaneSelection.Left, this.alphaPath);
                window.LeftFilePath.Focus();
                Assert.AreEqual(this.alphaPath, window.LeftFilePath.SelectedText);

                window.LeftFilePath.Text = "typing";
                window.Width += 60;
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Assert.AreEqual("typing", window.LeftFilePath.Text);

                window.RightFilePath.Focus();
                StringAssert.EndsWith(window.LeftFilePath.Text, "alpha.txt");
                Assert.AreEqual("Left · alpha.txt", window.LeftFileName.Text);
            });
        }

        /// <summary>
        /// Verifies that Enter starts nothing while another file is still loading.
        /// </summary>
        [STATestMethod]
        public void EnterIsIgnoredWhileLoading()
        {
            WaitingReader reader = new WaitingReader();

            RunInWindow(
                async window =>
                {
                    Task firstLoad = window.LoadFileAsync(PaneSelection.Left, this.alphaPath);
                    await TypeAndPressAsync(window, window.RightFilePath, this.betaPath, Key.Enter, 4);
                    Assert.AreEqual(1, reader.ReadCount);

                    reader.Finish();
                    await firstLoad;
                    Assert.AreEqual("Left · alpha.txt", window.LeftFileName.Text);
                    Assert.AreEqual("Right · No file selected", window.RightFileName.Text);
                },
                reader);
        }

        /// <summary>
        /// Runs a test in a window that is shown outside the screen.
        /// </summary>
        /// <param name="test">The test to run.</param>
        /// <param name="reader">The file reader to use, or null for the real one.</param>
        private static void RunInWindow(Func<MainWindow, Task> test, ITextFileReader? reader = null)
        {
            UiTest.Run(async () =>
            {
                MainWindow window = new MainWindow(reader ?? new TextFileReader(), new FileComparer())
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
                    await test(window);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Puts text in a path box, presses a key in it and waits until the window is idle.
        /// </summary>
        /// <param name="window">The window that holds the box.</param>
        /// <param name="pathBox">The path box to use.</param>
        /// <param name="text">The text to put in the box.</param>
        /// <param name="key">The key to press.</param>
        /// <param name="maximumWaits">The most times to wait 25 milliseconds after Enter.</param>
        /// <returns>A task that completes when the key has been handled.</returns>
        private static async Task TypeAndPressAsync(
            MainWindow window,
            TextBox pathBox,
            string text,
            Key key,
            int maximumWaits = 200)
        {
            string statusBefore = window.ComparisonStatus.Text;
            pathBox.Focus();
            pathBox.Text = text;
            pathBox.RaiseEvent(new KeyEventArgs(
                Keyboard.PrimaryDevice,
                PresentationSource.FromVisual(pathBox),
                0,
                key)
            {
                RoutedEvent = Keyboard.KeyDownEvent,
            });

            // Loading works in the background, so give it a moment to finish and update the window.
            for (int i = 0; i < maximumWaits && key == Key.Enter; i++)
            {
                await Task.Delay(25);

                if (window.ComparisonStatus.Text != statusBefore && window.OpenLeftButton.IsEnabled)
                {
                    break;
                }
            }

            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        }

        /// <summary>
        /// Reads files only after the test allows it, so a load can be kept running.
        /// </summary>
        private sealed class WaitingReader : ITextFileReader
        {
            /// <summary>
            /// Completes when the test allows reading.
            /// </summary>
            private readonly TaskCompletionSource allowed = new TaskCompletionSource();

            /// <summary>
            /// Gets the number of reads that were started.
            /// </summary>
            public int ReadCount { get; private set; }

            /// <summary>
            /// Lets every waiting read continue.
            /// </summary>
            public void Finish()
            {
                this.allowed.SetResult();
            }

            /// <summary>
            /// Waits for the test, then reads the file.
            /// </summary>
            /// <param name="filePath">The path of the file to read.</param>
            /// <param name="cancellationToken">The token that cancels the read.</param>
            /// <returns>The file's contents.</returns>
            public async Task<FileSnapshot> ReadAsync(
                string filePath,
                CancellationToken cancellationToken = default)
            {
                this.ReadCount++;
                await this.allowed.Task;
                return await new TextFileReader().ReadAsync(filePath, cancellationToken);
            }
        }
    }
}
