using System.Windows;
using CodeDiffStudio.Core;

namespace CodeDiffStudio
{
    /// <summary>
    /// Interaction logic for App.xaml.
    /// </summary>
    public partial class App : Application
    {
        /// <summary>
        /// Opens the main window with the user's saved settings.
        /// </summary>
        /// <param name="e">The startup event data.</param>
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            MainWindow window = new MainWindow();
            window.UseSettingsFile(SettingsFile.DefaultPath);
            window.Show();
        }
    }
}
