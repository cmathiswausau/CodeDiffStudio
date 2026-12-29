using System.IO;
using CodeDiffStudio.Core;

namespace CodeDiffStudio.UiTests
{
    /// <summary>
    /// Tests the folders where the file windows start.
    /// </summary>
    [TestClass]
    public sealed class MainWindowStartFolderTests
    {
        /// <summary>
        /// Verifies that opening a file in either pane remembers its folder, that settings files have
        /// a folder of their own, and that both come back in a new window.
        /// </summary>
        [STATestMethod]
        public void LastFoldersAreRemembered()
        {
            UiTest.Run(async () =>
            {
                string folder = Directory.CreateTempSubdirectory("CodeDiffStudio-").FullName;
                string leftFolder = Directory.CreateDirectory(Path.Combine(folder, "left")).FullName;
                string rightFolder = Directory.CreateDirectory(Path.Combine(folder, "right")).FullName;
                string savedFolder = Directory.CreateDirectory(Path.Combine(folder, "saved")).FullName;
                string loadedFolder = Directory.CreateDirectory(Path.Combine(folder, "loaded")).FullName;
                string settingsPath = Path.Combine(folder, "settings.json");
                string leftPath = Path.Combine(leftFolder, "file.txt");
                string rightPath = Path.Combine(rightFolder, "file.txt");
                string savedPath = Path.Combine(savedFolder, "chosen.json");
                string loadedPath = Path.Combine(loadedFolder, "chosen.json");
                File.WriteAllText(leftPath, "one");
                File.WriteAllText(rightPath, "two");
                MainWindow first = new MainWindow();
                MainWindow second = new MainWindow();

                try
                {
                    first.UseSettingsFile(settingsPath);
                    Assert.IsNull(first.LastFileFolder);
                    Assert.IsNull(first.LastSettingsFolder);

                    await first.LoadFileAsync(PaneSelection.Left, leftPath);
                    Assert.AreEqual(leftFolder, first.LastFileFolder);

                    await first.LoadFileAsync(PaneSelection.Right, rightPath);
                    Assert.AreEqual(rightFolder, first.LastFileFolder);

                    first.SaveSettings(savedPath, true);
                    Assert.AreEqual(savedFolder, first.LastSettingsFolder);

                    File.Copy(savedPath, loadedPath);
                    await first.LoadSettingsAsync(loadedPath);
                    Assert.AreEqual(loadedFolder, first.LastSettingsFolder);
                    Assert.AreEqual(rightFolder, first.LastFileFolder);

                    first.SaveSettings(settingsPath, false);
                    second.UseSettingsFile(settingsPath);
                    Assert.AreEqual(rightFolder, second.LastFileFolder);
                    Assert.AreEqual(loadedFolder, second.LastSettingsFolder);
                }
                finally
                {
                    first.Close();
                    second.Close();
                    Directory.Delete(folder, true);
                }
            });
        }

        /// <summary>
        /// Verifies the order: the last folder, then the default folder, then the app's own folder. A
        /// folder that is blank or gone is skipped.
        /// </summary>
        [TestMethod]
        public void BlankLastFolderUsesDefaultFolder()
        {
            string last = Path.GetTempPath();
            string chosen = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string missing = Path.Combine(last, $"CodeDiffStudio-{Guid.NewGuid():N}");

            Assert.AreEqual(last, MainWindow.GetStartFolder(last, chosen));
            Assert.AreEqual(chosen, MainWindow.GetStartFolder(null, chosen));
            Assert.AreEqual(chosen, MainWindow.GetStartFolder(string.Empty, chosen));
            Assert.AreEqual(chosen, MainWindow.GetStartFolder(missing, chosen));
            Assert.AreEqual(AppContext.BaseDirectory, MainWindow.GetStartFolder(null, null));
            Assert.AreEqual(AppContext.BaseDirectory, MainWindow.GetStartFolder(string.Empty, string.Empty));
            Assert.AreEqual(AppContext.BaseDirectory, MainWindow.GetStartFolder(missing, missing));
        }

        /// <summary>
        /// Verifies that a default folder in the settings file is used and is still there after the
        /// app saves the file again.
        /// </summary>
        [STATestMethod]
        public void DefaultFolderSurvivesSaving()
        {
            string folder = Directory.CreateTempSubdirectory("CodeDiffStudio-").FullName;
            string settingsPath = Path.Combine(folder, "settings.json");
            SettingsFile.Save(settingsPath, new AppSettings { DefaultFolder = folder });
            MainWindow window = new MainWindow();

            try
            {
                window.UseSettingsFile(settingsPath);
                Assert.AreEqual(folder, window.DefaultFolder);

                window.SaveSettings(settingsPath, false);
                Assert.AreEqual(folder, SettingsFile.Load(settingsPath).DefaultFolder);
            }
            finally
            {
                window.Close();
                Directory.Delete(folder, true);
            }
        }
    }
}
