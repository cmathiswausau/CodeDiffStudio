using System.Text.Json;

namespace CodeDiffStudio.Tests.Services
{
    /// <summary>
    /// Contains tests for saving and loading the settings file. Every test uses its own temporary
    /// folder, never the real settings file.
    /// </summary>
    [TestClass]
    public sealed class SettingsFileTests
    {
        /// <summary>
        /// The temporary folder used by the current test.
        /// </summary>
        private string folder = string.Empty;

        /// <summary>
        /// The settings file used by the current test. Its folder does not exist yet.
        /// </summary>
        private string settingsPath = string.Empty;

        /// <summary>
        /// Chooses a new temporary folder.
        /// </summary>
        [TestInitialize]
        public void ChooseTemporaryFolder()
        {
            this.folder = Path.Combine(Path.GetTempPath(), $"CodeDiffStudio-{Guid.NewGuid():N}");
            this.settingsPath = Path.Combine(this.folder, "settings.json");
        }

        /// <summary>
        /// Removes the temporary folder.
        /// </summary>
        [TestCleanup]
        public void RemoveTemporaryFolder()
        {
            if (Directory.Exists(this.folder))
            {
                Directory.Delete(this.folder, true);
            }
        }

        /// <summary>
        /// Verifies that every setting comes back, and that saving creates the folder and leaves no
        /// temporary file behind.
        /// </summary>
        [TestMethod]
        public void SavedSettingsComeBack()
        {
            SettingsFile.Save(this.settingsPath, new AppSettings
            {
                IsWindowMaximized = true,
                DefaultFolder = @"C:\Default",
                LastFileFolder = @"C:\Files",
                LastSettingsFolder = @"C:\Settings",
                LeftPaneShare = 0.3,
                SaveAutomatically = false,
                WindowLeft = -1200.5,
                WindowTop = 20,
                WindowWidth = 900,
                WindowHeight = 600,
                Rules = new ComparisonRules
                {
                    IgnoreAllWhitespace = true,
                    IgnoreCase = true,
                    IgnoreLeadingAndTrailingWhitespace = true,
                    IgnoreLineEndings = true,
                    IgnoreMissingFinalLineEnding = true,
                },
            });

            AppSettings loaded = SettingsFile.Load(this.settingsPath);

            Assert.IsTrue(loaded.IsWindowMaximized);
            Assert.AreEqual(@"C:\Default", loaded.DefaultFolder);
            Assert.AreEqual(@"C:\Files", loaded.LastFileFolder);
            Assert.AreEqual(@"C:\Settings", loaded.LastSettingsFolder);
            Assert.AreEqual(0.3, loaded.LeftPaneShare);
            Assert.IsFalse(loaded.SaveAutomatically);
            Assert.AreEqual(-1200.5, loaded.WindowLeft);
            Assert.AreEqual(20.0, loaded.WindowTop);
            Assert.AreEqual(900.0, loaded.WindowWidth);
            Assert.AreEqual(600.0, loaded.WindowHeight);
            Assert.IsTrue(loaded.Rules.IgnoreAllWhitespace);
            Assert.IsTrue(loaded.Rules.IgnoreCase);
            Assert.IsTrue(loaded.Rules.IgnoreLeadingAndTrailingWhitespace);
            Assert.IsTrue(loaded.Rules.IgnoreLineEndings);
            Assert.IsTrue(loaded.Rules.IgnoreMissingFinalLineEnding);
            Assert.HasCount(1, Directory.GetFiles(this.folder));
        }

        /// <summary>
        /// Verifies that settings missing from the file get their defaults.
        /// </summary>
        [TestMethod]
        public void MissingSettingsGetDefaults()
        {
            this.WriteSettingsText("{}");

            AppSettings loaded = SettingsFile.Load(this.settingsPath);

            Assert.IsFalse(loaded.IsWindowMaximized);
            Assert.AreEqual(0.5, loaded.LeftPaneShare);
            Assert.IsTrue(loaded.SaveAutomatically);
            Assert.IsNull(loaded.WindowLeft);
            Assert.IsNull(loaded.WindowTop);
            Assert.IsNull(loaded.WindowWidth);
            Assert.IsNull(loaded.WindowHeight);
            Assert.IsFalse(loaded.Rules.IgnoreCase);
        }

        /// <summary>
        /// Verifies that settings added by a newer version are ignored and the known ones are used.
        /// </summary>
        [TestMethod]
        public void SettingsFromNewerVersionAreIgnored()
        {
            this.WriteSettingsText(
                "{ \"Theme\": { \"Name\": \"Dark\" }, \"LeftPaneShare\": 0.4, " +
                "\"Rules\": { \"IgnoreCase\": true, \"IgnoreComments\": true } }");

            AppSettings loaded = SettingsFile.Load(this.settingsPath);

            Assert.AreEqual(0.4, loaded.LeftPaneShare);
            Assert.IsTrue(loaded.Rules.IgnoreCase);
        }

        /// <summary>
        /// Verifies that a file without valid settings is reported as invalid data.
        /// </summary>
        /// <param name="text">The text of the damaged file.</param>
        [TestMethod]
        [DataRow("")]
        [DataRow("null")]
        [DataRow("[]")]
        [DataRow("not settings")]
        [DataRow("{ \"LeftPaneShare\": 0.4")]
        [DataRow("{ \"LeftPaneShare\": \"wide\" }")]
        [DataRow("{ \"Rules\": null }")]
        public void DamagedFileIsReported(string text)
        {
            this.WriteSettingsText(text);

            Assert.ThrowsExactly<InvalidDataException>(() => SettingsFile.Load(this.settingsPath));
        }

        /// <summary>
        /// Verifies that a missing file is reported as a file error.
        /// </summary>
        [TestMethod]
        public void MissingFileIsReported()
        {
            Assert.Throws<IOException>(() => SettingsFile.Load(this.settingsPath));
        }

        /// <summary>
        /// Verifies that a save that fails keeps the previous settings.
        /// </summary>
        [TestMethod]
        public void FailedSaveKeepsPreviousSettings()
        {
            SettingsFile.Save(this.settingsPath, new AppSettings { LeftPaneShare = 0.3 });

            // A folder with the temporary file's name stops the new text from being written.
            Directory.CreateDirectory(this.settingsPath + ".tmp");

            Assert.ThrowsExactly<UnauthorizedAccessException>(
                () => SettingsFile.Save(this.settingsPath, new AppSettings { LeftPaneShare = 0.7 }));
            Assert.AreEqual(0.3, SettingsFile.Load(this.settingsPath).LeftPaneShare);
        }

        /// <summary>
        /// Verifies that the file holds only the known settings, so no file text can get in.
        /// A new setting must be added here on purpose.
        /// </summary>
        [TestMethod]
        public void FileContainsOnlyKnownSettings()
        {
            SettingsFile.Save(this.settingsPath, new AppSettings());

            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(this.settingsPath));
            string[] names = document.RootElement.EnumerateObject().Select(setting => setting.Name).ToArray();

            CollectionAssert.AreEquivalent(
                new[]
                {
                    "DefaultFolder",
                    "IsWindowMaximized",
                    "LastFileFolder",
                    "LastSettingsFolder",
                    "LeftPaneShare",
                    "Rules",
                    "SaveAutomatically",
                    "WindowHeight",
                    "WindowLeft",
                    "WindowTop",
                    "WindowWidth",
                },
                names);
        }

        /// <summary>
        /// Verifies that the real settings file belongs to the Windows user and is outside the
        /// app's own folder.
        /// </summary>
        [TestMethod]
        public void DefaultPathIsInUserFolder()
        {
            string userFolder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

            Assert.StartsWith(userFolder, SettingsFile.DefaultPath);
            Assert.IsFalse(SettingsFile.DefaultPath.StartsWith(AppContext.BaseDirectory, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Writes the settings file's text directly.
        /// </summary>
        /// <param name="text">The text to write.</param>
        private void WriteSettingsText(string text)
        {
            Directory.CreateDirectory(this.folder);
            File.WriteAllText(this.settingsPath, text);
        }
    }
}
