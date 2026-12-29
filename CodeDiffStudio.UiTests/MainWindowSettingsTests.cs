using System.IO;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;

namespace CodeDiffStudio.UiTests
{
    /// <summary>
    /// Contains tests for restoring the window, splitter and rules from a settings file. Every test
    /// uses its own temporary folder, never the real settings file.
    /// </summary>
    [TestClass]
    public sealed class MainWindowSettingsTests
    {
        /// <summary>
        /// The temporary folder used by the current test.
        /// </summary>
        private string folder = string.Empty;

        /// <summary>
        /// The settings file used by the current test.
        /// </summary>
        private string settingsPath = string.Empty;

        /// <summary>
        /// Creates a new temporary folder.
        /// </summary>
        [TestInitialize]
        public void CreateTemporaryFolder()
        {
            this.folder = Path.Combine(Path.GetTempPath(), $"CodeDiffStudio-{Guid.NewGuid():N}");
            this.settingsPath = Path.Combine(this.folder, "settings.json");
            Directory.CreateDirectory(this.folder);
        }

        /// <summary>
        /// Removes the temporary folder.
        /// </summary>
        [TestCleanup]
        public void RemoveTemporaryFolder()
        {
            Directory.Delete(this.folder, true);
        }

        /// <summary>
        /// Verifies that the size, position and rules come back in the next window, and that the
        /// window shows the restored rules.
        /// </summary>
        [STATestMethod]
        public void WindowAndRulesComeBack()
        {
            MainWindow first = this.OpenWindow();
            first.Left = 40;
            first.Top = 30;
            first.Width = 700;
            first.Height = 400;
            first.ChangeRulesAsync(new ComparisonRules { IgnoreCase = true }).GetAwaiter().GetResult();
            first.Close();

            MainWindow second = this.OpenWindow();

            try
            {
                Assert.AreEqual(40.0, second.Left);
                Assert.AreEqual(30.0, second.Top);
                Assert.AreEqual(700.0, second.Width);
                Assert.AreEqual(400.0, second.Height);
                Assert.AreEqual(WindowState.Normal, second.WindowState);
                Assert.AreEqual("Ignoring: case", second.ActiveRules.Text);
                Assert.IsTrue(second.IgnoreCaseMenuItem.IsChecked);
                Assert.IsTrue(second.ExactComparisonMenuItem.IsEnabled);
            }
            finally
            {
                second.Close();
            }
        }

        /// <summary>
        /// Verifies that a moved splitter comes back in the next window.
        /// </summary>
        [STATestMethod]
        public void SplitterComesBack()
        {
            MainWindow first = this.OpenWindow();
            ShowOffScreen(first);
            AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(first.PaneSplitter);
            ((ITransformProvider)peer).Move(-90, 0);
            first.UpdateLayout();
            double leftWidth = first.LeftFileContents.ActualWidth;
            double rightWidth = first.RightFileContents.ActualWidth;
            first.Close();

            MainWindow second = this.OpenWindow();
            ShowOffScreen(second);

            try
            {
                Assert.IsLessThan(rightWidth - 100, leftWidth);
                Assert.AreEqual(leftWidth, second.LeftFileContents.ActualWidth, 1);
                Assert.AreEqual(rightWidth, second.RightFileContents.ActualWidth, 1);
            }
            finally
            {
                second.Close();
            }
        }

        /// <summary>
        /// Verifies that a maximized window comes back maximized and keeps its normal size.
        /// </summary>
        [STATestMethod]
        public void MaximizedWindowComesBack()
        {
            MainWindow first = this.OpenWindow();
            ShowOffScreen(first);
            first.WindowState = WindowState.Maximized;
            first.Close();

            MainWindow second = this.OpenWindow();

            try
            {
                // Maximizing before the window exists would put it on the main monitor.
                Assert.AreEqual(WindowState.Normal, second.WindowState);
                Assert.AreEqual(700.0, second.Width, 1);
                Assert.AreEqual(400.0, second.Height, 1);

                ShowOffScreen(second);

                Assert.AreEqual(WindowState.Maximized, second.WindowState);
            }
            finally
            {
                second.Close();
            }
        }

        /// <summary>
        /// Verifies that a position no monitor shows is not used.
        /// </summary>
        /// <param name="left">The saved left position.</param>
        [STATestMethod]
        [DataRow("90000")]
        [DataRow("-90000")]
        [DataRow("1e300")]
        public void PositionOutsideMonitorsIsNotUsed(string left)
        {
            this.WriteSettingsText(
                $"{{ \"WindowLeft\": {left}, \"WindowTop\": 20, \"WindowWidth\": 700, \"WindowHeight\": 400 }}");

            MainWindow window = this.OpenWindow();

            try
            {
                Assert.IsTrue(double.IsNaN(window.Left));
                Assert.IsTrue(double.IsNaN(window.Top));
                Assert.AreEqual(700.0, window.Width);
            }
            finally
            {
                window.Close();
            }
        }

        /// <summary>
        /// Verifies that sizes and shares that make no sense are corrected.
        /// </summary>
        /// <param name="size">The saved width and height.</param>
        /// <param name="share">The saved share of the left pane.</param>
        [STATestMethod]
        [DataRow("-5", "-1")]
        [DataRow("1e300", "7")]
        public void ImpossibleSizesAreCorrected(string size, string share)
        {
            this.WriteSettingsText(
                $"{{ \"WindowWidth\": {size}, \"WindowHeight\": {size}, \"LeftPaneShare\": {share} }}");

            MainWindow window = this.OpenWindow();

            try
            {
                Assert.IsInRange(window.MinWidth, Math.Max(window.MinWidth, SystemParameters.VirtualScreenWidth), window.Width);
                Assert.IsInRange(window.MinHeight, Math.Max(window.MinHeight, SystemParameters.VirtualScreenHeight), window.Height);
                Assert.AreEqual(window.LeftPaneColumn.Width, window.RightPaneColumn.Width);
            }
            finally
            {
                window.Close();
            }
        }

        /// <summary>
        /// Verifies that the first run, without a settings file, opens with the defaults and no
        /// message.
        /// </summary>
        [STATestMethod]
        public void MissingFileUsesDefaults()
        {
            MainWindow window = this.OpenWindow();

            try
            {
                Assert.AreEqual(800.0, window.Width);
                Assert.AreEqual("Exact comparison", window.ActiveRules.Text);
                Assert.AreEqual("Open two files to compare.", window.ComparisonStatus.Text);
            }
            finally
            {
                window.Close();
            }
        }

        /// <summary>
        /// Verifies that a damaged file does not stop the window, which says that it uses the
        /// defaults.
        /// </summary>
        [STATestMethod]
        public void DamagedFileUsesDefaults()
        {
            this.WriteSettingsText("not settings");

            MainWindow window = this.OpenWindow();

            try
            {
                Assert.AreEqual(800.0, window.Width);
                Assert.AreEqual("Exact comparison", window.ActiveRules.Text);
                Assert.StartsWith("The saved settings could not be read", window.ComparisonStatus.Text);
            }
            finally
            {
                window.Close();
            }
        }

        /// <summary>
        /// Verifies that the window still opens and closes when the settings cannot be written.
        /// </summary>
        [STATestMethod]
        public void UnwritableFileDoesNotStopWindow()
        {
            // A folder with the settings file's name can be neither read nor replaced.
            Directory.CreateDirectory(this.settingsPath);
            MainWindow window = this.OpenWindow();
            bool isClosed = false;
            window.Closed += (sender, e) => isClosed = true;

            window.Close();

            Assert.IsTrue(isClosed);
            Assert.IsTrue(Directory.Exists(this.settingsPath));
        }

        /// <summary>
        /// Verifies that closing leaves the file alone when automatic saving is off.
        /// </summary>
        [STATestMethod]
        public void ClosingKeepsFileWhenAutomaticSavingIsOff()
        {
            const string Text = "{ \"SaveAutomatically\": false, \"LeftPaneShare\": 0.4 }";
            this.WriteSettingsText(Text);

            MainWindow window = this.OpenWindow();
            window.Width = 700;
            window.Close();

            Assert.AreEqual(Text, File.ReadAllText(this.settingsPath));
        }

        /// <summary>
        /// Verifies that turning automatic saving off is remembered, and that the menu shows it in
        /// the next window.
        /// </summary>
        [STATestMethod]
        public void TurningAutomaticSavingOffIsRemembered()
        {
            MainWindow first = this.OpenWindow();
            Assert.IsTrue(first.SaveSettingsAutomaticallyMenuItem.IsChecked);
            first.Width = 700;
            Click(first.SaveSettingsAutomaticallyMenuItem);
            first.Width = 900;
            first.Close();

            MainWindow second = this.OpenWindow();

            try
            {
                Assert.IsFalse(second.SaveSettingsAutomaticallyMenuItem.IsChecked);
                Assert.IsFalse(SettingsFile.Load(this.settingsPath).SaveAutomatically);

                Click(second.SaveSettingsAutomaticallyMenuItem);
                Assert.IsTrue(SettingsFile.Load(this.settingsPath).SaveAutomatically);
            }
            finally
            {
                second.Close();
            }
        }

        /// <summary>
        /// Verifies that Save Settings Now saves the rules while automatic saving is off.
        /// </summary>
        [STATestMethod]
        public void SaveNowSavesWhenAutomaticSavingIsOff()
        {
            this.WriteSettingsText("{ \"SaveAutomatically\": false }");
            MainWindow window = this.OpenWindow();

            window.ChangeRulesAsync(new ComparisonRules { IgnoreCase = true }).GetAwaiter().GetResult();
            Assert.IsFalse(SettingsFile.Load(this.settingsPath).Rules.IgnoreCase);

            Click(window.SaveSettingsNowMenuItem);
            Assert.StartsWith("Settings saved.", window.ComparisonStatus.Text);
            window.ChangeRulesAsync(ComparisonRules.Exact).GetAwaiter().GetResult();
            window.Close();

            AppSettings saved = SettingsFile.Load(this.settingsPath);
            Assert.IsTrue(saved.Rules.IgnoreCase);
            Assert.IsFalse(saved.SaveAutomatically);
        }

        /// <summary>
        /// Verifies that a failed save says so and names the file.
        /// </summary>
        [STATestMethod]
        public void FailedSaveShowsMessage()
        {
            MainWindow window = this.OpenWindow();

            try
            {
                Directory.CreateDirectory(this.settingsPath);
                Click(window.SaveSettingsNowMenuItem);

                Assert.StartsWith("Couldn't save the settings:", window.ComparisonStatus.Text);
                Assert.Contains(this.settingsPath, window.ComparisonStatus.Text);
            }
            finally
            {
                window.Close();
            }
        }

        /// <summary>
        /// Verifies that loading applies the rules and compares the open files again, and leaves the
        /// window, the splitter and automatic saving as they are.
        /// </summary>
        [STATestMethod]
        public void LoadingAppliesOnlyRulesAndComparesAgain()
        {
            UiTest.Run(async () =>
            {
                string leftPath = Path.Combine(this.folder, "left.txt");
                string rightPath = Path.Combine(this.folder, "right.txt");
                string chosenPath = Path.Combine(this.folder, "chosen.json");
                File.WriteAllText(leftPath, "one");
                File.WriteAllText(rightPath, "ONE");
                File.WriteAllText(
                    chosenPath,
                    "{ \"WindowWidth\": 710, \"WindowHeight\": 410, \"LeftPaneShare\": 0.3, \"SaveAutomatically\": false, \"Rules\": { \"IgnoreCase\": true } }");

                MainWindow window = this.OpenWindow();

                try
                {
                    await window.LoadFileAsync(PaneSelection.Left, leftPath);
                    await window.LoadFileAsync(PaneSelection.Right, rightPath);

                    await window.LoadSettingsAsync(chosenPath);

                    Assert.AreEqual(800.0, window.Width);
                    Assert.AreEqual(450.0, window.Height);
                    Assert.AreEqual(window.LeftPaneColumn.Width, window.RightPaneColumn.Width);
                    Assert.AreEqual("Ignoring: case", window.ActiveRules.Text);
                    Assert.AreEqual(
                        "Text is equal under the active rules, but not identical.",
                        window.ComparisonStatus.Text);
                    Assert.IsTrue(window.SaveSettingsAutomaticallyMenuItem.IsChecked);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        /// <summary>
        /// Verifies that a damaged or missing file shows a message and changes nothing.
        /// </summary>
        /// <param name="exists">Whether the chosen file exists.</param>
        [STATestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void LoadingUnusableFileKeepsSettings(bool exists)
        {
            string chosenPath = Path.Combine(this.folder, "chosen.json");

            if (exists)
            {
                File.WriteAllText(chosenPath, "not settings");
            }

            MainWindow window = this.OpenWindow();

            try
            {
                window.ChangeRulesAsync(new ComparisonRules { IgnoreCase = true }).GetAwaiter().GetResult();
                window.LoadSettingsAsync(chosenPath).GetAwaiter().GetResult();

                Assert.StartsWith("Couldn't load the settings:", window.ComparisonStatus.Text);
                Assert.AreEqual("Ignoring: case", window.ActiveRules.Text);
                Assert.AreEqual(800.0, window.Width);
            }
            finally
            {
                window.Close();
            }
        }

        /// <summary>
        /// Verifies that loading does not shrink, move or restore a maximized window.
        /// </summary>
        [STATestMethod]
        public void LoadingLeavesMaximizedWindowAlone()
        {
            string chosenPath = Path.Combine(this.folder, "chosen.json");
            File.WriteAllText(chosenPath, "{ \"WindowWidth\": 710, \"Rules\": { \"IgnoreCase\": true } }");
            MainWindow window = this.OpenWindow();

            try
            {
                ShowOffScreen(window);
                window.WindowState = WindowState.Maximized;
                int changes = 0;
                window.StateChanged += (sender, e) => changes++;
                window.SizeChanged += (sender, e) => changes++;
                window.LocationChanged += (sender, e) => changes++;

                window.LoadSettingsAsync(chosenPath).GetAwaiter().GetResult();
                window.UpdateLayout();

                Assert.AreEqual("Ignoring: case", window.ActiveRules.Text);
                Assert.AreEqual(WindowState.Maximized, window.WindowState);
                Assert.AreEqual(0, changes);
            }
            finally
            {
                window.Close();
            }
        }

        /// <summary>
        /// Verifies that a file the user chooses holds only the rules, and that loading it brings
        /// them back.
        /// </summary>
        [STATestMethod]
        public void ChosenFileHoldsOnlyRules()
        {
            string chosenPath = Path.Combine(this.folder, "chosen.json");
            MainWindow window = this.OpenWindow();

            try
            {
                window.ChangeRulesAsync(new ComparisonRules { IgnoreCase = true }).GetAwaiter().GetResult();
                window.SaveSettings(chosenPath, true);
                window.ChangeRulesAsync(ComparisonRules.Exact).GetAwaiter().GetResult();
                window.LoadSettingsAsync(chosenPath).GetAwaiter().GetResult();

                string text = File.ReadAllText(chosenPath);
                Assert.Contains("\"Rules\"", text);
                Assert.DoesNotContain("Window", text);
                Assert.DoesNotContain("LeftPaneShare", text);
                Assert.DoesNotContain("SaveAutomatically", text);
                Assert.AreEqual("Ignoring: case", window.ActiveRules.Text);
            }
            finally
            {
                window.Close();
            }
        }

        /// <summary>
        /// Clicks a menu item, which also switches an item that can be checked.
        /// </summary>
        /// <param name="item">The menu item to click.</param>
        private static void Click(MenuItem item)
        {
            if (item.IsCheckable)
            {
                item.IsChecked = !item.IsChecked;
            }

            item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        }

        /// <summary>
        /// Shows a window outside the visible screen.
        /// </summary>
        /// <param name="window">The window to show.</param>
        private static void ShowOffScreen(MainWindow window)
        {
            window.Left = -10_000;
            window.Top = -10_000;
            window.Width = 700;
            window.Height = 400;
            window.ShowActivated = false;
            window.ShowInTaskbar = false;
            window.Show();
            window.UpdateLayout();
        }

        /// <summary>
        /// Creates a window that uses the test's settings file.
        /// </summary>
        /// <returns>The window, which is not shown yet.</returns>
        private MainWindow OpenWindow()
        {
            MainWindow window = new MainWindow();
            window.UseSettingsFile(this.settingsPath);
            return window;
        }

        /// <summary>
        /// Writes the settings file's text directly.
        /// </summary>
        /// <param name="text">The text to write.</param>
        private void WriteSettingsText(string text)
        {
            File.WriteAllText(this.settingsPath, text);
        }
    }
}
