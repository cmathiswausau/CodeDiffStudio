using System.Text.Json;

namespace CodeDiffStudio.Core
{
    /// <summary>
    /// Saves and loads the app's settings as a readable JSON text file.
    /// </summary>
    public static class SettingsFile
    {
        /// <summary>
        /// Contains the JSON choices: one setting per line, and an empty value is an error where a
        /// setting needs one.
        /// </summary>
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            RespectNullableAnnotations = true,
        };

        /// <summary>
        /// Gets the full path of the current Windows user's own settings file.
        /// </summary>
        public static string DefaultPath { get; } = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CodeDiff Studio",
            "settings.json");

        /// <summary>
        /// Loads settings from a file. A setting missing from the file gets its default, and a
        /// setting this version doesn't know is ignored.
        /// </summary>
        /// <param name="filePath">The full path of the settings file.</param>
        /// <returns>The loaded settings.</returns>
        /// <exception cref="InvalidDataException">The file does not contain valid settings.</exception>
        /// <exception cref="IOException">The file is missing or cannot be read.</exception>
        /// <exception cref="UnauthorizedAccessException">Access to the file is denied.</exception>
        public static AppSettings Load(string filePath)
        {
            string json = File.ReadAllText(filePath);

            try
            {
                AppSettings? settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);

                return settings ?? throw new InvalidDataException("The settings file is empty.");
            }
            catch (JsonException ex)
            {
                throw new InvalidDataException("The settings file is damaged.", ex);
            }
        }

        /// <summary>
        /// Saves all settings to a file and creates its folder when needed.
        /// </summary>
        /// <param name="filePath">The full path of the settings file.</param>
        /// <param name="settings">The settings to save.</param>
        /// <exception cref="IOException">The file cannot be written.</exception>
        /// <exception cref="UnauthorizedAccessException">Access to the file is denied.</exception>
        public static void Save(string filePath, AppSettings settings)
        {
            WriteText(filePath, JsonSerializer.Serialize(settings, JsonOptions));
        }

        /// <summary>
        /// Saves only the comparison rules to a file, so the file can be loaded without changing the
        /// window.
        /// </summary>
        /// <param name="filePath">The full path of the settings file.</param>
        /// <param name="rules">The comparison rules to save.</param>
        /// <exception cref="IOException">The file cannot be written.</exception>
        /// <exception cref="UnauthorizedAccessException">Access to the file is denied.</exception>
        public static void SaveRules(string filePath, ComparisonRules rules)
        {
            WriteText(filePath, JsonSerializer.Serialize(new { Rules = rules }, JsonOptions));
        }

        /// <summary>
        /// Writes a settings file. The new text goes to a temporary file first, so a failed save
        /// leaves the previous settings file whole.
        /// </summary>
        /// <param name="filePath">The full path of the settings file.</param>
        /// <param name="json">The text to write.</param>
        private static void WriteText(string filePath, string json)
        {
            string temporaryPath = filePath + ".tmp";

            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
            File.WriteAllText(temporaryPath, json);
            File.Move(temporaryPath, filePath, true);
        }
    }
}
